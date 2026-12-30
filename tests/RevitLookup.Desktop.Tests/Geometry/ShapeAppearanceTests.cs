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

using Avalonia;
using Avalonia.Media;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ShapeAppearanceTests
{
    private const string Red = "#FF0000";
    private const int DetailsWidth = 256;
    private const int TileWidth = 166;
    private const int NarrowPageWidth = 490;
    private const int WidePageWidth = 708;
    private const int PageHeight = 200;

    [Test]
    [MethodDataSource(nameof(ReadParts))]
    public async Task Render_Part_HasColorOfStyleWhileVisible(ShapeKind kind, ShapePart part)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);

        // Act
        var visibleCount = CountPixels(definition, new PartSettings { Part = part, LightColor = Red });
        var hiddenCount = CountPixels(definition, new PartSettings { Part = part, LightColor = Red, IsVisible = false });

        // Assert
        await Assert.That(visibleCount).IsGreaterThan(0);
        await Assert.That(hiddenCount).IsEqualTo(0);
    }

    [Test]
    public async Task Render_CompleteTransparency_ShowsOnlyLines()
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.BoundingBox);
        var part = new PartSettings { Part = ShapePart.Surface, LightColor = Red };

        // Act
        var count = CountPixels(definition, part, transparencyPercent: 100);

        // Assert
        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    public async Task Render_FaceWithoutTriangles_HasColorOfMesh()
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.Face);
        var edges = definition with { Sample = definition.Sample with { Triangles = [], Lines = [[0, 1, 2]] } };

        // Act
        var visibleCount = CountPixels(edges, new PartSettings { Part = ShapePart.Mesh, LightColor = Red });
        var hiddenCount = CountPixels(edges, new PartSettings { Part = ShapePart.Mesh, LightColor = Red, IsVisible = false });

        // Assert
        await Assert.That(visibleCount).IsGreaterThan(0);
        await Assert.That(hiddenCount).IsEqualTo(0);
    }

    [Test]
    [MatrixDataSource]
    public async Task Render_ChangedSetting_ChangesPicture([MatrixMethod<ShapeAppearanceTests>(nameof(ReadChanges))] SettingChange change, [Matrix(DetailsWidth, TileWidth)] int width)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == change.Kind);
        var settings = new ShapeSettings { TransparencyPercent = 50 };

        // Act
        var before = ReadPixels(definition, settings, width);
        var after = ReadPixels(definition, change.Apply(settings), width);

        // Assert
        await Assert.That(before.Zip(after).Count(static pixels => pixels.First != pixels.Second)).IsGreaterThan(0);
    }

    [Test]
    [MatrixDataSource]
    public async Task Render_ChangedSetting_ChangesPreview([MatrixMethod<ShapeAppearanceTests>(nameof(ReadPreviewChanges))] SettingChange change, [Matrix(NarrowPageWidth, WidePageWidth)] int width)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == change.Kind);
        var settings = new ShapeSettings { TransparencyPercent = 50 };

        // Act
        var before = ReadPreview(definition, settings, width);
        var after = ReadPreview(definition, change.Apply(settings), width);

        // Assert
        await Assert.That(before.SequenceEqual(after)).IsFalse();
    }

    [Test]
    [MatrixDataSource]
    public async Task Render_ChangedSize_PreservesSample([MatrixMethod<ShapeAppearanceTests>(nameof(ReadSizeChanges))] SettingChange change, [Matrix(DetailsWidth, TileWidth)] int width)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == change.Kind);

        // Act
        var before = ReadPixels(definition, new ShapeSettings(), width);
        var after = ReadPixels(definition, change.Apply(new ShapeSettings()), width);

        // Assert
        await Assert.That(before.SequenceEqual(after)).IsTrue();
    }

    [Test]
    [MatrixDataSource]
    public async Task Render_LargestSizes_HasSpaceToBorder([MatrixMethod<ShapeAppearanceTests>(nameof(ReadKinds))] ShapeKind kind, [Matrix(NarrowPageWidth, WidePageWidth)] int width)
    {
        // Arrange
        const int space = 8;
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);
        var settings = definition.Sizes.Where(static size => size.Name != SizeDefinition.Transparency.Name).Aggregate(new ShapeSettings(), static (settings, size) => size.Write(settings, size.Maximum));

        // Act
        var pixels = ReadPreview(definition, settings, width);

        // Assert
        var borderPixels = pixels.Index().Where(pixel => pixel.Index % width is var column && pixel.Index / width is var row && (column < space || column >= width - space || row < space || row >= PageHeight - space));

        await Assert.That(borderPixels.Select(static pixel => pixel.Item).All(static color => color.A == 0)).IsTrue();
    }

    public static IEnumerable<ShapeKind> ReadKinds()
    {
        return ShapeDefinition.All.Select(static definition => definition.Kind);
    }

    public static IEnumerable<SettingChange> ReadPreviewChanges()
    {
        return ReadChanges().Concat(ReadSizeChanges());
    }

    public static IEnumerable<SettingChange> ReadSizeChanges()
    {
        return
            from definition in ShapeDefinition.All
            from size in definition.Sizes
            where size.Name != SizeDefinition.Transparency.Name
            from value in new[] { size.Minimum, size.Maximum }
            where value != size.DefaultValue
            select new SettingChange(definition.Kind, $"{size.Name} {value}", settings => size.Write(settings, value));
    }

    public static IEnumerable<(ShapeKind Kind, ShapePart Part)> ReadParts()
    {
        return ShapeDefinition.All.SelectMany(static definition => definition.Parts.Where(static part => part.HasColor).Select(part => (definition.Kind, part.Part)));
    }

    public static IEnumerable<SettingChange> ReadChanges()
    {
        foreach (var definition in ShapeDefinition.All)
        {
            yield return new SettingChange(definition.Kind, "Transparency", static settings => settings with { TransparencyPercent = 80 });

            foreach (var part in definition.Parts)
            {
                yield return new SettingChange(definition.Kind, $"{part.Part} hidden", settings => settings.WithPart(settings.GetPart(part.Part) with { IsVisible = false }));

                if (part.HasColor)
                {
                    yield return new SettingChange(definition.Kind, $"{part.Part} color", settings => settings.WithPart(settings.GetPart(part.Part) with { LightColor = Red }));
                }
            }
        }
    }

    private static int CountPixels(ShapeDefinition definition, PartSettings part, int transparencyPercent = 0)
    {
        var pixels = ReadPixels(definition, new ShapeSettings { TransparencyPercent = transparencyPercent }.WithPart(part), DetailsWidth);

        return pixels.Count(static pixel => pixel == Color.Parse(Red));
    }

    private static Color[] ReadPixels(ShapeDefinition definition, ShapeSettings settings, int width)
    {
        var view = new GeometryView
        {
            Geometry = definition.Sample.CreateGeometry(),
            [ShapeAppearance.StyleProperty] = definition.CreateStyle(settings, ColorSet.Light)
        };

        return view.ReadPixels(new PixelSize(width, width * 3 / 4));
    }

    private static Color[] ReadPreview(ShapeDefinition definition, ShapeSettings settings, int width)
    {
        var view = new GeometryView
        {
            Geometry = definition.CreatePreview(settings),
            Frame = definition.CreatePreviewFrame(),
            [ShapeAppearance.StyleProperty] = definition.CreateStyle(settings, ColorSet.Light)
        };

        return view.ReadPixels(new PixelSize(width, PageHeight));
    }

    internal sealed record SettingChange(ShapeKind Kind, string Name, Func<ShapeSettings, ShapeSettings> Apply)
    {
        public override string ToString()
        {
            return $"{Kind}: {Name}";
        }
    }
}
