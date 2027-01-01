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

using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Elements;

internal sealed class ElementParametersTests : IDisposable
{
    private const int ReadMilliseconds = 10;

    private readonly InspectionClient _client = new();
    private readonly List<string> _readParameters = [];
    private readonly SampleWall _wall;

    public ElementParametersTests()
    {
        _wall = _client.Document.Add(new SampleWall { Id = 42 });
        _client.Document.Add(new SampleLevel { Id = 10, Name = "Ground floor" });

        Add("Length", new SampleLength(10), "CURVE_ELEM_LENGTH");
        Add("Mark", "Shared mark", builtInParameter: null);
        Add("Mark", "W-1", "ALL_MODEL_MARK");
        Add("Studs at 16\"", 8, builtInParameter: null);
        Add("Base Constraint", _client.Document.Elements[10], "WALL_BASE_CONSTRAINT");
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetMembers_OpenElement_ContainsItsParameters(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        var parameters = result.Members.Where(static member => member.Kind is MemberKind.Parameter).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(parameters.Select(static parameter => (parameter.Name, parameter.BuiltInParameter)))
                .IsEquivalentTo(new[] { ("Length", "CURVE_ELEM_LENGTH"), ("Mark", null), ("Mark", "ALL_MODEL_MARK"), ("Studs at 16\"", null), ("Base Constraint", "WALL_BASE_CONSTRAINT") }, CollectionOrdering.Matching);

            await Assert.That(parameters[0]).IsEqualTo(new InspectedMember
            {
                Kind = MemberKind.Parameter,
                Name = "Length",
                Group = "Dimensions",
                BuiltInParameter = "CURVE_ELEM_LENGTH",
                DeclaringType = typeof(SampleWall).ToString(),
                ReturnType = "System.Object",
                CanWrite = false,
                State = MemberState.Pending
            });

            await Assert.That(_readParameters).IsEmpty();
        }
    }

    [Test]
    public async Task GetMembers_HiddenAndSharedParameters_FollowTheVisibleOnesWithoutGuid(CancellationToken cancellationToken)
    {
        // Arrange
        _wall.Parameters.Insert(0, new SampleParameter("Design Option", "Main Model") { BuiltInParameter = "DESIGN_OPTION_ID", IsHidden = true });
        Add("Fire Compartment", "FC-01", builtInParameter: null, Guid.Parse("8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94"));
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        await Assert.That(result.Members.TakeLast(3).Select(static member => (member.Name, member.Guid)))
            .IsEquivalentTo(new (string, Guid?)[] { ("Base Constraint", null), ("Fire Compartment", null), ("Design Option", null) }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetMembers_ParametersOfTwoElements_ContainsNoParameters(CancellationToken cancellationToken)
    {
        // Arrange
        var otherWall = _client.Document.Add(new SampleWall { Id = 43 });
        otherWall.Parameters.Add(new SampleParameter("Length", new SampleLength(20)));
        _client.Identifiers.Objects["Lengths"] = new SampleParameterSet([_wall.Parameters[0], otherWall.Parameters[0]]);
        var collection = await _client.OpenAsync("Lengths", cancellationToken);

        // Act
        var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = collection.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        await Assert.That(result.Members.Select(static member => member.Kind)).DoesNotContain(MemberKind.Parameter);
    }

    [Test]
    public async Task GetMembers_OpenCollectionOfParameters_ContainsParametersOfItsElement(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var collection = await _client.OpenAsync("42.ParameterSet", cancellationToken);

        // Act
        var parametersOfWall = await GetParametersAsync(wall.ObjectId);
        var parametersOfCollection = await GetParametersAsync(collection.ObjectId);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parametersOfCollection).Count().IsEqualTo(5);
            await Assert.That(parametersOfCollection).IsEquivalentTo(parametersOfWall, CollectionOrdering.Matching);
            await Assert.That(_readParameters).IsEmpty();
        }

        async Task<InspectedMember[]> GetParametersAsync(string objectId)
        {
            var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = objectId, Filter = new MemberFilter() }, cancellationToken);

            return result.Members.Where(static member => member.Kind is MemberKind.Parameter).ToArray();
        }
    }

    [Test]
    public async Task GetMembers_CollectionAfterItsItems_ContainsParameters(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var collection = (CollectionValue)(await _client.ReadAsync(wall.ObjectId, ["ParameterSet"], cancellationToken))[0].Value!;

        // Act
        var countBefore = await CountParametersAsync();
        await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = collection.ObjectId }, cancellationToken));
        var countAfter = await CountParametersAsync();

        // Assert
        await Assert.That((countBefore, countAfter)).IsEqualTo((0, 5));

        async Task<int> CountParametersAsync()
        {
            var result = await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = collection.ObjectId, Filter = new MemberFilter() }, cancellationToken);

            return result.Members.Count(static member => member.Kind is MemberKind.Parameter);
        }
    }

    [Test]
    public async Task Read_ParameterOfCollection_ReturnsPathOfItsValue(CancellationToken cancellationToken)
    {
        // Arrange
        Add("Layer", new SampleLayer("Core", 0.5), "WALL_LAYER");
        var collection = await _client.OpenAsync("42.ParameterSet", cancellationToken);

        // Act
        var members = await _client.ReadAsync(collection.ObjectId, ["Parameters[\"CURVE_ELEM_LENGTH\"]", "Parameters[\"WALL_LAYER\"]"], cancellationToken);
        var layer = (ObjectValue)members[1].Value!;
        var result = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [layer.ObjectId] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value!.Text).IsEqualTo("3048 mm");
            await Assert.That(result.Objects[0].Path).IsEqualTo("42.ParameterSet[\"WALL_LAYER\"].AsElementId()");
        }
    }

    [Test]
    [Arguments("Parameters[\"CURVE_ELEM_LENGTH\"]", "Length", "3048 mm")]
    [Arguments("Parameters[\"ALL_MODEL_MARK\"]", "Mark", "W-1")]
    [Arguments("Parameters[\"Mark\"]", "Mark", "Shared mark")]
    [Arguments("Parameters[\"Studs at 16\\\"\"]", "Studs at 16\"", "8")]
    public async Task Read_PathOfParameter_ReturnsItsValue(string path, string expectedName, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, [path], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((members[0].Kind, members[0].Name, members[0].State)).IsEqualTo((MemberKind.Parameter, expectedName, MemberState.Evaluated));
            await Assert.That(members[0].Value!.Text).IsEqualTo(expectedText);
            await Assert.That(members[0].ComputationMilliseconds).IsEqualTo(ReadMilliseconds);
            await Assert.That(members[0].AllocatedBytes).IsNotNull();
            await Assert.That(_readParameters).IsEquivalentTo([expectedName]);
        }
    }

    [Test]
    public async Task Read_ValuesOfEachStorage_ReturnsThemAsRevitShowsThem(CancellationToken cancellationToken)
    {
        // Arrange
        _wall.Parameters.Clear();
        _wall.Parameters.Add(new SampleParameter("Structural", 1) { IsYesNo = true });
        _wall.Parameters.Add(new SampleParameter("Location Line", 2) { ValueText = "Finish Face: Exterior" });
        _wall.Parameters.Add(new SampleParameter("Story Count", 3) { ValueText = "3" });
        _wall.Parameters.Add(new SampleParameter("Absorptance", 0.7));
        _wall.Parameters.Add(new SampleParameter("Comments", value: null));
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, [.. _wall.Parameters.Select(static parameter => InspectionPath.CreateParameterPath(parameter.Name))], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Value!)).IsEquivalentTo(new InspectedValue[]
            {
                new EnumValue { Name = "Ja", Text = "Ja" },
                new EnumValue { Name = "Finish Face: Exterior", Text = "Finish Face: Exterior" },
                new NumberValue { Value = 3, Text = "3" },
                new NumberValue { Value = 0.7, Text = "0.7" },
                new NullValue { Shape = NullShape.Text, Text = "null" }
            }, CollectionOrdering.Matching);

            await Assert.That(members[0].Options!).IsEquivalentTo(["Ja", "Nein"], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94", "FC-01")]
    [Arguments("b1f7c9e2-5a04-4d3f-8c61-7e90a2d4f518", "North wing")]
    public async Task Read_GuidOfParameter_SelectsOneOfTwoWithSameName(string guid, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        Add("Fire Compartment", "FC-01", builtInParameter: null, Guid.Parse("8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94"));
        Add("Fire Compartment", "North wing", builtInParameter: null, Guid.Parse("b1f7c9e2-5a04-4d3f-8c61-7e90a2d4f518"));
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, [$"Parameters[\"{guid}\"]"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value!.Text).IsEqualTo(expectedText);
            await Assert.That(InspectionPath.CreateMemberPath(members[0])).IsEqualTo($"Parameters[\"{guid}\"]");
        }
    }

    [Test]
    public async Task Read_GuidsAfterTimeLimit_ReturnsDeclarationOfEachParameter(CancellationToken cancellationToken)
    {
        // Arrange
        string[] paths = ["Parameters[\"CURVE_ELEM_LENGTH\"]", "Parameters[\"b1f7c9e2-5a04-4d3f-8c61-7e90a2d4f518\"]", "Parameters[\"8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94\"]"];
        Add("Fire Compartment", "FC-01", builtInParameter: null, Guid.Parse("8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94"));
        Add("Fire Compartment", "North wing", builtInParameter: null, Guid.Parse("b1f7c9e2-5a04-4d3f-8c61-7e90a2d4f518"));
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(InspectionClient.CreateReadRequest([wall.ObjectId], paths) with { TimeLimitMilliseconds = 1 }, cancellationToken));

        // Assert
        var members = result.Objects[0].Members;

        using (Assert.Multiple())
        {
            await Assert.That(members.Skip(1).Select(static member => member.State)).IsEquivalentTo([MemberState.Pending, MemberState.Pending]);
            await Assert.That(members.Select(InspectionPath.CreateMemberPath)).IsEquivalentTo(paths, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Evaluate_NameOfParameter_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "Length", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var exception = await Assert.That(async () => await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken))).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "Length" });
    }

    [Test]
    public async Task Read_ParameterOfNestedElement_BelongsToThisElement(CancellationToken cancellationToken)
    {
        // Arrange
        _wall.WallType = _client.Document.Add(new SampleWallType { Id = 7 });
        _wall.WallType.Parameters.Add(new SampleParameter("Type Mark", "A") { BuiltInParameter = "ALL_MODEL_TYPE_MARK" });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["WallType.Parameters[\"ALL_MODEL_TYPE_MARK\"]"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].DeclaringType).IsEqualTo(typeof(SampleWallType).ToString());
            await Assert.That(members[0].Value).IsEqualTo(new TextValue { Text = "A" });
        }
    }

    [Test]
    public async Task Read_ParameterWithElement_OpensTheElement(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["Parameters[\"WALL_BASE_CONSTRAINT\"]"], cancellationToken);
        var level = (ObjectValue)members[0].Value!;
        var result = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [level.ObjectId] }, cancellationToken));

        // Assert
        await Assert.That((result.Objects[0].Path, result.Objects[0].Name)).IsEqualTo(("10", "Ground floor"));
    }

    [Test]
    public async Task Read_ParameterThatThrows_FailsOnlyItself(CancellationToken cancellationToken)
    {
        // Arrange
        _wall.Parameters.Insert(0, new SampleParameter("Volume", value: null) { Reading = static () => throw new InvalidOperationException("The wall has no volume.") });
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["Parameters[\"Volume\"]", "Parameters[\"Mark\"]"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.State)).IsEquivalentTo([MemberState.Failed, MemberState.Evaluated], CollectionOrdering.Matching);
            await Assert.That(members[0].Exception).IsEqualTo(new MemberExceptionInfo { Type = "System.InvalidOperationException", Message = "The wall has no volume." });
        }
    }

    [Test]
    public async Task Read_WithoutPaths_ContainsTheParametersAfterTheMembers(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, memberPaths: null, cancellationToken);

        // Assert
        await Assert.That(members.TakeLast(5).Select(static member => (member.Name, member.State)))
            .IsEquivalentTo([("Length", MemberState.Evaluated), ("Mark", MemberState.Evaluated), ("Mark", MemberState.Evaluated), ("Studs at 16\"", MemberState.Evaluated), ("Base Constraint", MemberState.Evaluated)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_WithoutPathsAfterTimeLimit_ReturnsTheDeclarationsOfTheRemainingParameters(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var request = InspectionClient.CreateReadRequest([wall.ObjectId]) with { TimeLimitMilliseconds = 2 * ReadMilliseconds };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects[0].Members.TakeLast(5).Select(static member => (member.Name, member.State)))
                .IsEquivalentTo([("Length", MemberState.Evaluated), ("Mark", MemberState.Evaluated), ("Mark", MemberState.Pending), ("Studs at 16\"", MemberState.Pending), ("Base Constraint", MemberState.Pending)], CollectionOrdering.Matching);

            await Assert.That(_readParameters).IsEquivalentTo(["Length", "Mark"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_TimeLimit_ReturnsTheDeclarationsOfTheRemainingParameters(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        string[] paths = ["Parameters[\"CURVE_ELEM_LENGTH\"]", "Parameters[\"ALL_MODEL_MARK\"]", "WallType.Parameters[\"ALL_MODEL_TYPE_MARK\"]"];
        var request = InspectionClient.CreateReadRequest([wall.ObjectId], paths) with { TimeLimitMilliseconds = 1 };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        await Assert.That(result.Objects[0].Members.Select(static member => (member.Kind, member.Name, member.Group, member.State))).IsEquivalentTo(new (MemberKind, string, string?, MemberState)[]
        {
            (MemberKind.Parameter, "Length", "Dimensions", MemberState.Evaluated),
            (MemberKind.Parameter, "Mark", "Dimensions", MemberState.Pending),
            (MemberKind.Parameter, "ALL_MODEL_TYPE_MARK", null, MemberState.Pending)
        }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_UnknownParameter_FailsWithItsKey(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["Parameters[\"Height\"]"], cancellationToken);

        // Assert
        await Assert.That(members[0].State).IsEqualTo(MemberState.Failed);
    }

    private void Add(string name, object value, string? builtInParameter, Guid? guid = null)
    {
        _wall.Parameters.Add(new SampleParameter(name, value) { Group = "Dimensions", BuiltInParameter = builtInParameter, Guid = guid, IsReadOnly = true, Reading = Read });
        return;

        void Read()
        {
            _readParameters.Add(name);
            _client.TimeProvider.Advance(TimeSpan.FromMilliseconds(ReadMilliseconds));
        }
    }
}
