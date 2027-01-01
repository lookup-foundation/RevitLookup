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

using System.Globalization;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Values;

internal sealed class ValueConversionTests
{
    public static IEnumerable<Func<(object?, InspectedValue)>> GetPlainValues()
    {
        yield return () => (null, new NullValue { Shape = NullShape.Object, Text = "null" });
        yield return () => (true, new BooleanValue { Value = true, Text = "true" });
        yield return () => (42, new NumberValue { Value = 42, Text = "42" });
        yield return () => (0.1, new NumberValue { Value = 0.1, Text = "0.1" });
        yield return () => (-0.0, new NumberValue { Value = 0, Text = "0" });
        yield return () => (DayOfWeek.Friday, new EnumValue { Name = "Friday", Text = "Friday" });
        yield return () => ("Brick", new TextValue { Text = "Brick" });
        yield return () => (new string('a', 21), new TextValue { Text = new string('a', 20), Length = 21 });
        yield return () => (new string('a', 19) + "\U0001F9F1", new TextValue { Text = new string('a', 19), Length = 21 });
        yield return () => (@"C:\Models\a.rvt", new FileValue { Path = @"C:\Models\a.rvt", Text = @"C:\Models\a.rvt" });
        yield return () => (@"\\server\a.rvt", new FileValue { Path = @"\\server\a.rvt", Text = @"\\server\a.rvt" });
        yield return () => ("Width: 5", new TextValue { Text = "Width: 5" });
        yield return () => (new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), new TextValue { Text = "2026-01-02T03:04:05Z" });
        yield return () => (new SampleColor(), new ColorValue { Hex = "#336699", Text = "#336699" });
    }

    [Test]
    [MethodDataSource(nameof(GetPlainValues))]
    public async Task Read_PlainValue_HasItsKind(object? value, InspectedValue expectedValue, CancellationToken cancellationToken)
    {
        // Act
        var member = await ReadExtensionAsync(value, cancellationToken);

        // Assert
        await Assert.That(member.Value).IsEqualTo(expectedValue);
    }

    [Test]
    public async Task Read_NumberInGermanCulture_HasDecimalPoint(CancellationToken cancellationToken)
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        // Act
        var member = await ReadExtensionAsync(1234.5, cancellationToken);

        // Assert
        await Assert.That(member.Value!.Text).IsEqualTo("1234.5");
    }

    [Test]
    public async Task Read_NumberWithSpecification_IsQuantity(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(new SampleLength(0.1));
        var length = await client.OpenAsync("7.Layers[0].Value", cancellationToken);
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var quantity = await client.ReadAsync(length.ObjectId, ["Feet"], cancellationToken);
        var number = await client.ReadAsync(layer.ObjectId, ["Width"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(quantity[0].Value).IsEqualTo(new QuantityValue { Value = 0.1 * 304.8, Unit = "mm", InternalValue = 0.1, Text = "30.48 mm" });
            await Assert.That(number[0].Value).IsEqualTo(new NumberValue { Value = 0.4, Text = "0.4" });
        }
    }

    [Test]
    public async Task Read_List_ReturnsTheTextsOfTheFirstItems(CancellationToken cancellationToken)
    {
        // Act
        var member = await ReadExtensionAsync(new List<object?> { 1, null, "Brick", "Air" }, cancellationToken);

        // Assert
        var collection = await Assert.That(member.Value).IsTypeOf<CollectionValue>();

        using (Assert.Multiple())
        {
            await Assert.That(collection!.ItemCount).IsEqualTo(4);
            await Assert.That(collection.FirstItems).IsEquivalentTo(["1", "null", "Brick"], CollectionOrdering.Matching);
            await Assert.That(collection.Text).IsEqualTo("4 items");
        }
    }

    [Test]
    [Arguments(0, "0 items")]
    [Arguments(1, "1 item")]
    [Arguments(100_000, "100,000 items")]
    public async Task Read_List_HasCountWithGroupSeparator(int count, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        // Act
        var member = await ReadExtensionAsync(Enumerable.Range(1, count).ToList(), cancellationToken);

        // Assert
        await Assert.That(member.Value!.Text).IsEqualTo(expectedText);
    }

    public static IEnumerable<Func<(IVariant, string, string[])>> GetVariants()
    {
        yield return () => (Variants.Values<string>(2).Add("Existing", "Phase 1").Add("New", "Phase 2"), "2 variants", ["Phase 1: Existing", "Phase 2: New"]);
        yield return () => (Variants.Values<SampleLayer>(2).Add(new SampleLayer("Brick", 0.4), "Core").Add(new SampleLayer("Air", 0.1), "Finish"), "2 variants", ["Core", "Finish"]);
        yield return () => (Variants.Values<double>(2).Add(0.5).Add(0.25), "2 variants", ["0.5", "0.25"]);
        yield return () => (Variants.Values<object>(3).Add(DayOfWeek.Monday, "Sunday").Add(0.5, "Brick").Add(new SampleColor(), "Color"), "3 variants", ["Sunday: Monday", "Brick: 0.5", "Color: #336699"]);
        yield return () => (Variants.Empty<double>(), "0 variants", []);
        yield return () => (Variants.Values<string>(2).Add("Brick", new string('a', 21)).Add("Air", "Air"), "2 variants", [new string('a', 20), "Air: Air"]);
    }

    [Test]
    [MethodDataSource(nameof(GetVariants))]
    public async Task Read_Variants_ReturnsTheirNamesWithPlainValues(IVariant variants, string expectedText, string[] expectedItems, CancellationToken cancellationToken)
    {
        // Act
        var member = await ReadExtensionAsync(variants, cancellationToken);

        // Assert
        var collection = await Assert.That(member.Value).IsTypeOf<CollectionValue>();

        using (Assert.Multiple())
        {
            await Assert.That(collection!.Text).IsEqualTo(expectedText);
            await Assert.That(collection.FirstItems).IsEquivalentTo(expectedItems, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_VariantsWithQuantities_HaveQuantitiesWithoutDescriptions(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleEdge>(static edge => new SampleEdgeDescriptor(edge))
            .Add<SampleLayer>(static _ => new ConfiguredDescriptor(static configuration => configuration.Extension("Edges").Register(() => Variants.Values<SampleEdge>(2)
                .Add(new SampleEdge(1), "Core")
                .Add(new SampleEdge(2)))))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var members = await client.ReadAsync(layer.ObjectId, ["Edges"], cancellationToken);

        // Assert
        var collection = (CollectionValue)members[0].Value!;

        using (Assert.Multiple())
        {
            await Assert.That(collection.FirstItems).IsEquivalentTo(["Core", "SampleEdge, 609.6 mm"], CollectionOrdering.Matching);
            await Assert.That(collection.FirstQuantities!.Select(static quantity => quantity?.Text)).IsEquivalentTo([null, "609.6 mm"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_Image_HasItsSizeAndOpens(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(new SampleImage(4000, 3000));
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var members = await client.ReadAsync(layer.ObjectId, ["Value"], cancellationToken);
        var image = (ImageValue)members[0].Value!;
        var result = await client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [image.ObjectId] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((image.WidthPixels, image.HeightPixels, image.Text)).IsEqualTo((4000, 3000, "4000 × 3000 pixels"));
            await Assert.That(result.Objects[0].Type).IsEqualTo(typeof(SampleImage).ToString());
        }
    }

    [Test]
    public async Task Read_SameElementTwice_HasTheSameIdentity(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = new SampleWallType { Id = 8 };
        using var client = CreateClient(wallType);
        client.Document.Add(wallType);
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var first = (ObjectValue)(await client.ReadAsync(layer.ObjectId, ["Value"], cancellationToken))[0].Value!;
        var second = (ObjectValue)(await client.ReadAsync(layer.ObjectId, ["Value"], cancellationToken))[0].Value!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(second.ObjectId).IsNotEqualTo(first.ObjectId);
            await Assert.That(first.Identity).IsEqualTo($"{client.Document.Id}/8");
            await Assert.That(second.Identity).IsEqualTo(first.Identity);
        }
    }

    [Test]
    public async Task Read_ObjectWithoutIdentifier_HasNoIdentity(CancellationToken cancellationToken)
    {
        // Act
        var member = await ReadExtensionAsync(new SampleLayer("Brick", 0.4), cancellationToken);

        // Assert
        await Assert.That(((ObjectValue)member.Value!).Identity).IsNull();
    }

    [Test]
    public async Task Read_NullText_HasTheShapeOfText(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = new InspectionClient();
        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer(null!, 0.4) } });
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);

        // Act
        var members = await client.ReadAsync(layer.ObjectId, ["Name"], cancellationToken);

        // Assert
        await Assert.That(members[0].Value).IsEqualTo(new NullValue { Shape = NullShape.Text, Text = "null" });
    }

    [Test]
    public async Task Read_File_HasItsPath(CancellationToken cancellationToken)
    {
        // Arrange
        var file = new FileInfo(Path.Combine(Path.GetTempPath(), "a.rvt"));

        // Act
        var member = await ReadExtensionAsync(file, cancellationToken);

        // Assert
        await Assert.That(((FileValue)member.Value!).Path).IsEqualTo(file.FullName);
    }

    private static async Task<InspectedMember> ReadExtensionAsync(object? value, CancellationToken cancellationToken)
    {
        using var client = CreateClient(value);
        var layer = await client.OpenAsync("7.Layers[0]", cancellationToken);
        var members = await client.ReadAsync(layer.ObjectId, ["Value"], cancellationToken);

        return members[0];
    }

    private static InspectionClient CreateClient(object? value)
    {
        var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleLayer>(_ => new ConfiguredDescriptor(configuration => configuration.Extension("Value").Register(() => value)))
            .Build());

        client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4) } });

        return client;
    }
}
