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

using System.Text.Json.Serialization;
using Autodesk.RevitSamples;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Playground.Revit.Tests.Samples;

/// <summary>
///     Compares the members of a sample with the kinds of values that the contracts declare.
/// </summary>
internal sealed class SampleValuesTests
{
    private const string SamplePath = "Samples[\"Sample 1\"]";

    [Test]
    public async Task Read_Sample_ContainsEachKindOfValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var expectedTypes = typeof(InspectedValue).GetCustomAttributes(typeof(JsonDerivedTypeAttribute), inherit: false)
            .Select(static attribute => ((JsonDerivedTypeAttribute)attribute).DerivedType)
            .Except([typeof(UnknownValue)]);

        // Act
        var values = (await ReadMembersAsync(connection, cancellationToken)).Select(static member => member.Value).OfType<InspectedValue>().ToArray();
        var types = values.Concat(values.OfType<ObjectValue>().Select(static value => value.Quantity).OfType<InspectedValue>()).Select(static value => value.GetType()).ToHashSet();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(expectedTypes.Except(types).Select(static type => type.Name)).IsEmpty();
            await Assert.That(GetMissing(values.OfType<NullValue>().Select(static value => value.Shape))).IsEmpty();
        }
    }

    [Test]
    public async Task Read_Sample_ContainsEachKindAndStateOfMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var members = await ReadMembersAsync(connection, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            // Only an element has parameters
            await Assert.That(GetMissing(members.Select(static member => member.Kind), MemberKind.Parameter)).IsEmpty();
            await Assert.That(GetMissing(members.Select(static member => member.State))).IsEmpty();
            await Assert.That(GetMissing(members.SelectMany(static member => member.Attributes ?? []))).IsEmpty();
        }
    }

    [Test]
    public async Task Open_ValuesOfSample_HaveEachPreviewWithoutElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        string[] members = [nameof(NumberSample.Line), nameof(ObjectSample.Image)];

        // Act
        var kinds = new List<PreviewKind>();
        foreach (var member in members)
        {
            var inspectedObject = await connection.OpenAsync($"{SamplePath}.{member}", cancellationToken);
            kinds.Add(inspectedObject.PreviewKind!.Value);
        }

        // Assert
        // The other previews show a wall type, a room, a sheet, and a material
        await Assert.That(GetMissing(kinds, PreviewKind.CompoundStructure, PreviewKind.RoomBoundary, PreviewKind.Sheet, PreviewKind.Color)).IsEmpty();
    }

    [Test]
    public async Task GetMembers_Sample_ReturnsGroupForEachClassFromBaseToDerivedClass(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var expectedClasses = new List<string>();

        for (var type = typeof(EnumerableSample); type != typeof(object); type = type.BaseType!)
        {
            expectedClasses.Add(type.FullName!);
        }

        // Act
        var members = await GetMembersAsync(connection, await connection.OpenAsync(SamplePath, cancellationToken), cancellationToken);
        var classes = members.Where(static member => member.Kind is not MemberKind.Extension).Select(static member => member.DeclaringType).Distinct();

        // Assert
        await Assert.That(classes).IsEquivalentTo(expectedClasses);
    }

    [Test]
    public async Task GetItems_Sample_ReturnsAllItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = sample.ObjectId }, cancellationToken);
        var lastItem = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [items.ObjectIds[^1]] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(items.ObjectIds).Count().IsEqualTo(2_000);
            await Assert.That(lastItem.Objects[0].Name).IsEqualTo("Item 2000");
        }
    }

    [Test]
    [Arguments(nameof(EventSample.HandledEvent), "EventHandler")]
    [Arguments(nameof(EventSample.StaticEvent), "EventHandler")]
    public async Task Read_EventOfSample_ReturnsEvent(string name, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var member = (await connection.ReadAsync(sample.ObjectId, cancellationToken, name))[0];

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Kind).IsEqualTo(MemberKind.Event);
            await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(member.Value!.Text).IsEqualTo(expectedText);
        }
    }

    [Test]
    [Arguments(SamplePath)]
    [Arguments($"{SamplePath}.{nameof(CollectionSample.Dictionary)}")]
    [Arguments("Application.Documents")]
    public async Task GetMembers_Collection_DisablesEnumerator(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var members = await GetMembersAsync(connection, await connection.OpenAsync(path, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(members.Where(static member => member.Name is "GetEnumerator").Select(static member => member.State)).IsEquivalentTo([MemberState.Disabled]);
    }

    /// <summary>
    ///     Returns the declarations before the reading and the members after it.
    /// </summary>
    private static async Task<IReadOnlyList<InspectedMember>> ReadMembersAsync(EmulatedConnection connection, CancellationToken cancellationToken)
    {
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);
        var declarations = await GetMembersAsync(connection, sample, cancellationToken);
        var paths = declarations.Where(static member => member.State is MemberState.Pending).Select(InspectionPath.CreateMemberPath);
        var members = await connection.ReadAsync(sample.ObjectId, cancellationToken, [..paths]);
        var evaluation = new EvaluateMemberRequest { ObjectId = sample.ObjectId, MemberName = nameof(MethodSample.ResetCallCount), Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 200 };
        var evaluatedMember = await connection.Client.Inspection.EvaluateAsync(evaluation, cancellationToken);

        return [..declarations, ..members, evaluatedMember];
    }

    private static async Task<IReadOnlyList<InspectedMember>> GetMembersAsync(EmulatedConnection connection, InspectedObject sample, CancellationToken cancellationToken)
    {
        var filter = new MemberFilter { IncludeStaticMembers = true, IncludeUnsupported = true, IncludeFields = true, IncludePrivateMembers = true };

        return (await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = sample.ObjectId, Filter = filter }, cancellationToken)).Members;
    }

    /// <summary>
    ///     Finds the known values of an enumeration that neither the samples nor the exceptions contain.
    /// </summary>
    private static IEnumerable<TEnum> GetMissing<TEnum>(IEnumerable<TEnum> values, params TEnum[] exceptions) where TEnum : struct, Enum
    {
        return Enum.GetValues<TEnum>().Where(static value => value.ToString() is not "UnknownFutureValue").Except(values).Except(exceptions);
    }
}
