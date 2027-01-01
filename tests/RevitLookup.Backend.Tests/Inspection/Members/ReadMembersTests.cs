// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Members;

internal sealed class ReadMembersTests : IDisposable
{
    private const int MemberCount = 200;

    private static readonly TimeSpan MemberTime = TimeSpan.FromMilliseconds(3);

    private readonly List<string> _calls = [];
    private readonly InspectionClient _client;

    public ReadMembersTests()
    {
        _client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(_ => new ConfiguredDescriptor(ConfigureLayer))
            .Build());
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Read_ObjectWithTwoHundredMembers_BlocksRevitForAtMostFiftyMilliseconds(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenLayersAsync(count: 1, cancellationToken);
        var timeSlices = new List<TimeSpan>();

        // Act
        var request = _client.Inspection.ReadMembersAsync(InspectionClient.CreateReadRequest(objectIds), cancellationToken);

        while (_client.RevitThread.HasPostedAction)
        {
            var start = _client.TimeProvider.GetTimestamp();
            _client.RevitThread.RunIdle();
            timeSlices.Add(_client.TimeProvider.GetElapsedTime(start));
        }

        // Assert
        var result = await request;

        using (Assert.Multiple())
        {
            await Assert.That(result.Objects[0].Members.Count(static member => member is { Kind: MemberKind.Extension, State: MemberState.Evaluated })).IsEqualTo(MemberCount);
            await Assert.That(timeSlices).Count().IsGreaterThanOrEqualTo(12);
            await Assert.That(timeSlices).All(static timeSlice => timeSlice <= TimeSpan.FromMilliseconds(50));
        }
    }

    [Test]
    public async Task Read_CanceledSet_CallsNoFurtherMember(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenLayersAsync(count: 10, cancellationToken);
        var openObjectCount = _client.Objects.Registry.Count;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var request = _client.Inspection.ReadMembersAsync(InspectionClient.CreateReadRequest(objectIds), cancellation.Token);
        _client.RevitThread.RunIdle();
        var callCount = _calls.Count;
        await cancellation.CancelAsync();
        _client.RevitThread.RunAll();

        // Assert
        await Assert.That(async () => await request).Throws<OperationCanceledException>();

        using (Assert.Multiple())
        {
            await Assert.That(callCount).IsBetween(1, MemberCount);
            await Assert.That(_calls).Count().IsEqualTo(callCount);
            await Assert.That(_client.RevitThread.HasPostedAction).IsFalse();
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(openObjectCount);
        }
    }

    [Test]
    public async Task Read_VisibleMembersFirst_CallsThemBeforeTheRemainingMembers(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenLayersAsync(count: 1, cancellationToken);

        // Act
        var visibleRequest = _client.Inspection.ReadMembersAsync(InspectionClient.CreateReadRequest(objectIds, ["Value150", "Value151"]), cancellationToken);
        var remainingRequest = _client.Inspection.ReadMembersAsync(InspectionClient.CreateReadRequest(objectIds), cancellationToken);
        _client.RevitThread.RunAll();
        await Task.WhenAll(visibleRequest, remainingRequest);

        // Assert
        await Assert.That(_calls.Take(3)).IsEquivalentTo(["Value150", "Value151", "Value0"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(1, 1)]
    [Arguments(30, 10)]
    public async Task Read_TimeLimit_ReturnsTheRemainingMembersPending(int timeLimitMilliseconds, int expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenLayersAsync(count: 2, cancellationToken);
        var request = InspectionClient.CreateReadRequest(objectIds) with { TimeLimitMilliseconds = timeLimitMilliseconds };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_calls).Count().IsEqualTo(expectedCount);
            await Assert.That(result.Objects[0].Members.Count(static member => member is { Kind: MemberKind.Extension, State: MemberState.Pending, Value: null })).IsEqualTo(MemberCount - expectedCount);
            await Assert.That(result.Objects[1].Members.Count(static member => member.State is MemberState.Pending)).IsEqualTo(result.Objects[1].Members.Count);
            await Assert.That(result.Objects[1].Members.Select(static member => member.Name)).IsEquivalentTo(result.Objects[0].Members.Select(static member => member.Name));
        }
    }

    [Test]
    public async Task Read_TimeLimitWithPaths_ReturnsOneMemberForEachPath(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenLayersAsync(count: 1, cancellationToken);
        var request = InspectionClient.CreateReadRequest(objectIds, ["Value1", "Value2", "Name", "Name.Length"]) with { TimeLimitMilliseconds = 1 };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        var members = result.Objects[0].Members;

        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => (member.Name, member.State))).IsEquivalentTo([("Value1", MemberState.Evaluated), ("Value2", MemberState.Pending), ("Name", MemberState.Pending), ("Length", MemberState.Pending)]);
            await Assert.That(members[2].DeclaringType).IsEqualTo(typeof(SampleLayer).FullName);
        }
    }

    [Test]
    public async Task Read_MembersOfWall_HaveTheirStates(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = _client.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
        var description = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(description.ObjectId, null, cancellationToken);

        // Assert
        var states = members.ToLookup(static member => member.Name);

        using (Assert.Multiple())
        {
            await Assert.That(states["Name"].Single().State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(states["Demolish"].Single().State).IsEqualTo(MemberState.Deferred);
            await Assert.That(wall.DemolishCount).IsEqualTo(0);
            await Assert.That(states["Material"].Single().State).IsEqualTo(MemberState.Failed);
            await Assert.That(states["Material"].Single().Exception).IsEqualTo(new MemberExceptionInfo { Type = "System.InvalidOperationException", Message = "The wall has no material." });
            await Assert.That(states["FindNeighbor"]).IsEmpty();
            await Assert.That(states["ListFields"]).IsEmpty();
        }
    }

    [Test]
    public async Task Read_MembersOfDocument_OnlyEventHasNoTimeAndMemory(CancellationToken cancellationToken)
    {
        // Arrange
        var document = await _client.OpenAsync("Document", cancellationToken);

        // Act
        var members = await _client.ReadAsync(document.ObjectId, ["Id", "GetHashCode()", "Saving"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => (member.Kind, member.State))).IsEquivalentTo([(MemberKind.Property, MemberState.Evaluated), (MemberKind.Method, MemberState.Evaluated), (MemberKind.Event, MemberState.Evaluated)], CollectionOrdering.Matching);
            await Assert.That(members.Select(static member => member.ComputationMilliseconds is null)).IsEquivalentTo([false, false, true], CollectionOrdering.Matching);
            await Assert.That(members.Select(static member => member.AllocatedBytes is null)).IsEquivalentTo([false, false, true], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("ToString()", MemberKind.Method, typeof(object))]
    [Arguments("Renumbered", MemberKind.Event, typeof(SampleRoom))]
    [Arguments("Name", MemberKind.Property, typeof(SampleRoom))]
    public async Task Read_NameOfSeveralMembers_SelectsSupportedMostDerivedMember(string path, MemberKind expectedKind, Type expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleRoom { Id = 42, Number = "101" });
        var room = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(room.ObjectId, [path], cancellationToken);

        // Assert
        await Assert.That((members[0].Kind, members[0].DeclaringType, members[0].State)).IsEqualTo((expectedKind, expectedType.FullName!, MemberState.Evaluated));
    }

    [Test]
    public async Task Read_PathOfGenericMethod_RequiresArguments(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var description = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(description.ObjectId, ["ListFields()"], cancellationToken);

        // Assert
        await Assert.That((members[0].Name, members[0].State, members[0].Exception)).IsEqualTo(("ListFields", MemberState.ArgumentsRequired, null));
    }

    [Test]
    public async Task Read_MemberThatRequiresTransaction_IsDeferred(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var description = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(description.ObjectId, ["FlippedSide"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].State).IsEqualTo(MemberState.Deferred);
            await Assert.That(members[0].Exception).IsNull();
            await Assert.That(_client.Model.Transactions).IsEmpty();
        }
    }

    [Test]
    public async Task Read_DisabledMember_IsNotInTheResultWithoutPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(static _ => new ConfiguredDescriptor(static configuration => configuration.Member(nameof(SampleLayer.Name)).Disable()))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4) } });
        var description = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var members = await client.ReadAsync(description.ObjectId, null, cancellationToken);
        var selectedMembers = await client.ReadAsync(description.ObjectId, ["Name"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Name)).DoesNotContain("Name");
            await Assert.That(selectedMembers[0].State).IsEqualTo(MemberState.Disabled);
        }
    }

    [Test]
    public async Task Read_NestedPaths_ReturnTheMembersInTheOrderOfThePaths(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = _client.Document.Add(new SampleWallType { Id = 7, Name = "Exterior", Layers = { new SampleLayer("Brick", 0.4), new SampleLayer("Air", 0.2) } });
        _client.Document.Add(new SampleWall { Id = 42, WallType = wallType });
        _client.Document.Add(new SampleWall { Id = 43 });
        var wall = await _client.OpenAsync("42", cancellationToken);
        var wallWithoutType = await _client.OpenAsync("43", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["WallType.Layers[1].Name", "WallType.Name", "WallType.Layers[5]", "Color"], cancellationToken);
        var emptyMembers = await _client.ReadAsync(wallWithoutType.ObjectId, ["WallType.Name"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value).IsEqualTo(new TextValue { Text = "Air" });
            await Assert.That(members[1].Value).IsEqualTo(new TextValue { Text = "Exterior" });
            await Assert.That(members[2].State).IsEqualTo(MemberState.Failed);
            await Assert.That(members[3].Exception!.Type).IsEqualTo("System.MissingMemberException");
            await Assert.That(emptyMembers[0].Value).IsEqualTo(new NullValue { Shape = NullShape.Object, Text = "null" });
        }
    }

    [Test]
    public async Task Read_PathsOfItems_ReturnObjects(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4), new SampleLayer("Air", 0.2) } });
        var wallType = await _client.OpenAsync("7", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wallType.ObjectId, ["Layers[0]", "Layers[1]"], cancellationToken);

        // Assert
        var descriptions = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = members.Select(static member => ((ObjectValue)member.Value!).ObjectId).ToArray() }, cancellationToken));
        await Assert.That(descriptions.Objects.Select(static item => item.Path)).IsEquivalentTo(["7.Layers[0]", "7.Layers[1]"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Read_ElementDeletedBetweenTimeSlices_CallsNoFurtherMember(bool hasPaths, CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = await OpenLayersAsync(count: 1, cancellationToken);
        var layer = _client.Document.Elements.Values.OfType<SampleWallType>().Single().Layers[0];
        var paths = hasPaths ? Enumerable.Range(0, MemberCount).Select(static number => $"Value{number}").ToList() : null;

        // Act
        var request = _client.Inspection.ReadMembersAsync(InspectionClient.CreateReadRequest(objectIds, paths), cancellationToken);
        _client.RevitThread.RunIdle();
        var callCount = _calls.Count;
        layer.IsValid = false;
        _client.RevitThread.RunAll();

        // Assert
        var exception = await Assert.That(async () => await request).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo(objectIds);
            await Assert.That(callCount).IsBetween(1, MemberCount - 1);
            await Assert.That(_calls).Count().IsEqualTo(callCount);
        }
    }

    [Test]
    public async Task Read_ValueThatCannotBeConverted_FailsOnlyItsMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(static _ => new ConfiguredDescriptor(static configuration =>
            {
                configuration.Extension("Colors").Register(static () => new List<SampleColor> { new() });
                configuration.Extension("Lengths").Register(EnumerateLengths);
                configuration.Extension("Text").Register(static () => "Brick");
            }))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var members = await client.ReadAsync(layer.ObjectId, ["Colors", "Lengths", "Text"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.State)).IsEquivalentTo([MemberState.Evaluated, MemberState.Failed, MemberState.Evaluated], CollectionOrdering.Matching);
            await Assert.That(members[1].Exception).IsEqualTo(new MemberExceptionInfo { Type = "System.InvalidOperationException", Message = "The iterator is invalid." });
        }

        return;

        static IEnumerable<SampleLength> EnumerateLengths()
        {
            yield return new SampleLength(1);
            throw new InvalidOperationException("The iterator is invalid.");
        }
    }

    private async Task<IReadOnlyList<string>> OpenLayersAsync(int count, CancellationToken cancellationToken)
    {
        var wallType = _client.Document.Add(new SampleWallType { Id = 7 });
        wallType.Layers.AddRange(Enumerable.Range(0, count).Select(static number => new SampleLayer($"Layer {number}", 0.4)));

        var objectIds = new List<string>();

        for (var i = 0; i < count; i++)
        {
            var description = await _client.OpenAsync($"7.Layers[{i}]", cancellationToken);
            objectIds.Add(description.ObjectId);
        }

        return objectIds;
    }

    private void ConfigureLayer(IMemberConfigurator configuration)
    {
        for (var i = 0; i < MemberCount; i++)
        {
            var name = $"Value{i}";

            configuration.Extension(name).Register(() =>
            {
                _calls.Add(name);
                _client.TimeProvider.Advance(MemberTime);

                return name;
            });
        }
    }
}
