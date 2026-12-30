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

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class FailedVariantTests : IDisposable
{
    private static readonly MemberException MissingMaterial = new() { Type = "System.InvalidOperationException", Message = "The wall has no material." };

    private readonly InspectionClient _client;

    public FailedVariantTests()
    {
        _client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleWall>(static wall => new ConfiguredDescriptor(configuration =>
            {
                configuration.Extension("Materials").Register(() => Variants.Values<string>(3).Add("Brick", "Core").Add(() => wall.Material, "Finish").Add("Air", "Cavity"));
                configuration.Extension("Sides").Register(() => Variants.Values<string>(3).Add("Left", "Existing").Add(() => wall.Material, "Demolished").Add(() => wall.FlippedSide, "New"));
            }))
            .Build());

        _client.Document.Add(new SampleWall { Id = 42 });
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Read_MemberWithFailedVariant_ReturnsItsOtherValues(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(InspectionClient.CreateReadRequest([wall.ObjectId], ["Materials"]) with { MaxTextLength = 1000 }, cancellationToken));

        // Assert
        var member = result.Objects[0].Members[0];

        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(member.Exception).IsNull();
            await Assert.That(((CollectionValue)member.Value!).FirstItems).IsEquivalentTo(["Core: Brick", "Finish: InvalidOperationException", "Cavity: Air"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Describe_FailedVariant_HasExceptionWithoutValue(CancellationToken cancellationToken)
    {
        // Arrange
        var itemIds = await GetVariantIdsAsync(cancellationToken);

        // Act
        var result = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = itemIds }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects.Select(static item => item.Exception)).IsEquivalentTo([null, MissingMaterial, null], CollectionOrdering.Matching);
            await Assert.That(result.Objects.Select(static item => item.Value?.Text)).IsEquivalentTo(["Brick", null, "Air"], CollectionOrdering.Matching);
            await Assert.That(result.Objects.Select(static item => item.Key!)).IsEquivalentTo(["\"Core\"", "\"Finish\"", "\"Cavity\""], CollectionOrdering.Matching);
            await Assert.That(result.Objects[1].Name).IsEqualTo("InvalidOperationException");
        }
    }

    [Test]
    public async Task Read_MembersOfFailedVariant_FailWithItsException(CancellationToken cancellationToken)
    {
        // Arrange
        var itemIds = await GetVariantIdsAsync(cancellationToken);

        // Act
        var selectedMembers = await _client.ReadAsync(itemIds[1], ["Length"], cancellationToken);
        var allMembers = await _client.ReadAsync(itemIds[1], null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((selectedMembers[0].Name, selectedMembers[0].State, selectedMembers[0].Exception)).IsEqualTo(("Length", MemberState.Failed, MissingMaterial));
            await Assert.That(allMembers).IsEmpty();
        }
    }

    [Test]
    [Arguments("42.Materials[1]")]
    [Arguments("42.Materials[\"Finish\"]")]
    public async Task Open_FailedVariant_ReturnsItsException(string path, CancellationToken cancellationToken)
    {
        // Act
        var variant = await _client.OpenAsync(path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(variant.Exception).IsEqualTo(MissingMaterial);
            await Assert.That((variant.Path, variant.Key)).IsEqualTo(("42.Materials[\"Finish\"]", "\"Finish\""));
        }
    }

    [Test]
    [Arguments("42.Materials[\"Finish\"].Length", "[\"Finish\"]")]
    [Arguments("42.Materials[\"Paint\"]", "[\"Paint\"]")]
    [Arguments("42.Materials[3]", "[3]")]
    public async Task Open_PathWithoutObject_NamesMissingPart(string path, string expectedPart, CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await _client.OpenAsync(path, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = expectedPart });
    }

    [Test]
    [Arguments("Materials[1]")]
    [Arguments("Materials[\"Finish\"]")]
    [Arguments("Materials[\"Finish\"].Length")]
    public async Task Read_PathThroughFailedVariant_ReturnsItsException(string path, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, [path], cancellationToken);

        // Assert
        await Assert.That((members[0].State, members[0].Exception)).IsEqualTo((MemberState.Failed, MissingMaterial));
    }

    [Test]
    public async Task Read_VariantThatRequiresTransaction_DefersMember(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["Sides"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].State).IsEqualTo(MemberState.Deferred);
            await Assert.That(members[0].Exception).IsNull();
            await Assert.That(members[0].Value).IsNull();
            await Assert.That(_client.Model.Transactions).IsEmpty();
        }
    }

    [Test]
    public async Task Evaluate_VariantThatRequiresTransaction_ReturnsValuesOfTransaction(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = "Sides", Arguments = [], IsInTransaction = true, MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var member = await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(((CollectionValue)member.Value!).FirstItems).IsEquivalentTo(["Existing: Left", "Demolished: InvalidOperationException", "New: Flipped 1 times"], CollectionOrdering.Matching);
            await Assert.That(_client.Model.Transactions).IsEquivalentTo([(_client.Document, true)]);
        }
    }

    private async Task<IReadOnlyList<string>> GetVariantIdsAsync(CancellationToken cancellationToken)
    {
        var materials = await _client.OpenAsync("42.Materials", cancellationToken);
        var items = await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = materials.ObjectId }, cancellationToken));

        return items.ObjectIds;
    }
}
