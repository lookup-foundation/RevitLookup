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
using System.Windows.Media;
using Autodesk.RevitSamples;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Samples;

/// <summary>
///     Compares the members of a sample with the kinds of values that the contracts declare.
/// </summary>
internal sealed class SampleValuesTests
{
    private const string SamplePath = "Samples[\"Sample 1\"]";

    private readonly RevitValues _values = new(new RevitUnits());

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
    [Arguments(nameof(ColorSample.Opaque), "Autodesk.Revit.DB.Color", "#EFA7AE", new[] { "efa7ae", "0xFFEFA7AE", "239, 167, 174", "0.94f, 0.65f, 0.68f, 1f" })]
    [Arguments(nameof(ColorSample.SemiTransparent), "System.Windows.Media.Color", "#80EFA7AE", new[] { "80efa7ae", "0x80EFA7AE", "239, 167, 174", "0.94f, 0.65f, 0.68f, 0.5f" })]
    [Arguments(nameof(ColorSample.Transparent), "System.Windows.Media.Color", "#00FFFFFF", new[] { "00ffffff", "0x00FFFFFF", "255, 255, 255", "1f, 1f, 1f, 0f" })]
    public async Task Read_ColorOfSample_HasAlphaOnlyIfTranslucent(string member, string expectedType, string expectedText, string[] expectedNotations, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var value = (await connection.ReadAsync(sample.ObjectId, cancellationToken, member)).Single().Value;
        var color = await connection.OpenAsync($"{SamplePath}.{member}", cancellationToken);
        var notations = await connection.ReadAsync(color.ObjectId, cancellationToken, "HEX", "HEX int", "RGB", "VEC4");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value).IsEqualTo(new ColorValue { Hex = expectedText, Text = expectedText });
            await Assert.That((color.Type, color.Name)).IsEqualTo((expectedType, expectedText));
            await Assert.That(notations.Select(static notation => notation.Value!.Text)).IsEquivalentTo(expectedNotations, CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(nameof(ColorSample.SolidBrush), "#EFA7AE", "1")]
    [Arguments(nameof(ColorSample.TranslucentBrush), "#80EFA7AE", "0.5")]
    [Arguments(nameof(ColorSample.FrozenBrush), "#EFA7AE", "1")]
    public async Task Read_BrushWithOneColor_HasColorWithOpacityAndOpensBrush(string member, string expectedText, string expectedOpacity, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var value = (await connection.ReadAsync(sample.ObjectId, cancellationToken, member)).Single().Value;
        var brush = await connection.OpenAsync($"{SamplePath}.{member}", cancellationToken);
        var members = await connection.ReadAsync(brush.ObjectId, cancellationToken, "Color", "Opacity");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value).IsEqualTo(new ColorValue { Hex = expectedText, Text = expectedText });
            await Assert.That(brush.Type).IsEqualTo("System.Windows.Media.SolidColorBrush");
            await Assert.That(members.Select(static brushMember => brushMember.Value!.Text)).IsEquivalentTo(["#EFA7AE", expectedOpacity], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_GradientBrush_OpensBrushWithoutColor(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var member = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(ColorSample.GradientBrush))).Single();

        // Assert
        await Assert.That(member.Value).IsTypeOf<ObjectValue>();
    }

    [Test]
    [Arguments(-1, "#00EFA7AE")]
    [Arguments(2, "#EFA7AE")]
    public async Task ConvertValue_BrushWithOpacityOutOfRange_HasNearestAlpha(double opacity, string expectedText)
    {
        // Arrange
        var brush = new SolidColorBrush(Color.FromArgb(255, 239, 167, 174)) { Opacity = opacity };

        // Act
        var value = _values.ConvertValue(brush);

        // Assert
        await Assert.That(value).IsEqualTo(new ColorValue { Hex = expectedText, Text = expectedText });
    }

    [Test]
    public async Task ConvertValue_ColorOfDotNet_HasAlphaOnlyIfTranslucent()
    {
        using (Assert.Multiple())
        {
            await Assert.That(_values.ConvertValue(System.Drawing.Color.FromArgb(239, 167, 174))).IsEqualTo(new ColorValue { Hex = "#EFA7AE", Text = "#EFA7AE" });
            await Assert.That(_values.ConvertValue(System.Drawing.Color.FromArgb(128, 239, 167, 174))).IsEqualTo(new ColorValue { Hex = "#80EFA7AE", Text = "#80EFA7AE" });
        }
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
    public async Task Open_VariantByArgument_ReturnsItsValue(CancellationToken cancellationToken)
    {
        // Arrange
        const string path = $"{SamplePath}.{nameof(MethodSample.GetNextDay)}()";
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var member = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(MethodSample.GetNextDay))).Single();
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = ((CollectionValue)member.Value!).ObjectId }, cancellationToken);
        var variants = (await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken)).Objects;
        var openedVariants = await Task.WhenAll(variants.Select(variant => connection.OpenAsync($"{path}[{variant.Key}]", cancellationToken)));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((CollectionValue)member.Value).FirstItems).IsEquivalentTo(["Sunday: Monday", "Monday: Tuesday", "Tuesday: Wednesday", "Wednesday: Thursday", "Thursday: Friday"], CollectionOrdering.Matching);
            await Assert.That(variants.Select(static variant => variant.Key!)).IsEquivalentTo(Enum.GetNames<DayOfWeek>().Select(static day => $"\"{day}\""), CollectionOrdering.Matching);
            await Assert.That(variants.Select(static variant => variant.Value!.Text)).IsEquivalentTo(["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"], CollectionOrdering.Matching);
            await Assert.That(openedVariants.Select(static variant => variant.Name)).IsEquivalentTo(variants.Select(static variant => variant.Value!.Text), CollectionOrdering.Matching).Because("the key is the argument and not the value");
            await Assert.That(openedVariants[0].Path).IsEqualTo($"{path}[\"Sunday\"]");
        }
    }

    [Test]
    public async Task Read_VariantWithoutValue_HasMessageOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        const string path = $"{SamplePath}.{nameof(MethodSample.GetSegmentLength)}()";
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var member = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(MethodSample.GetSegmentLength))).Single();
        var fitting = await connection.OpenAsync($"{path}[\"Fitting\"]", cancellationToken);
        var duct = await connection.OpenAsync($"{path}[\"Duct\"]", cancellationToken);
        var flexDuct = await connection.OpenAsync($"{path}[\"Flex Duct\"]", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((CollectionValue)member.Value!).FirstItems).IsEquivalentTo([$"Duct: {duct.Name}", "Fitting: ArgumentException", $"Flex Duct: {flexDuct.Name}"], CollectionOrdering.Matching);
            await Assert.That(fitting.Exception).IsEqualTo(new MemberException { Type = "Autodesk.Revit.Exceptions.ArgumentException", Message = "The ElementId segmentId does not correspond to a valid section segment member." });
            await Assert.That(duct.Exception).IsNull();
        }
    }

    [Test]
    [Arguments("Samples[\"Sample 1\"]", 10, "#563C13")]
    [Arguments("Samples[\"Sample 2\"]", 1_000, "Item 1000")]
    [Arguments("Samples[\"Sample 3\"]", 10_000, "Item 10000")]
    public async Task GetItems_Sample_ReturnsAllItems(string path, int expectedCount, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(path, cancellationToken);

        // Act
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = sample.ObjectId }, cancellationToken);
        var lastItem = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [items.ObjectIds[^1]] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(items.ObjectIds).Count().IsEqualTo(expectedCount);
            await Assert.That(lastItem.Objects[0].Name).IsEqualTo(expectedName);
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
