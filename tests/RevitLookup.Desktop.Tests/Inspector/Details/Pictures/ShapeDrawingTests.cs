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
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ShapeDrawingTests
{
    private const string Red = "#FF0000";
    private const string Blue = "#0000FF";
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
        var visibleCount = CountPixels(definition, new PartSettings { Part = part, Color = Red });
        var hiddenCount = CountPixels(definition, new PartSettings { Part = part, Color = Red, IsVisible = false });

        // Assert
        await Assert.That(visibleCount).IsGreaterThan(0);
        await Assert.That(hiddenCount).IsEqualTo(0);
    }

    [Test]
    public async Task Render_CompleteTransparency_ShowsOnlyLines()
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.BoundingBox);
        var part = new PartSettings { Part = ShapePart.Surface, Color = Red };

        // Act
        var count = CountPixels(definition, part, transparencyPercent: 100);

        // Assert
        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    [Arguments(ShapeKind.BoundingBox)]
    [Arguments(ShapeKind.Solid)]
    public async Task Render_OpaqueSurface_CoversHiddenEdges(ShapeKind kind)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);
        var part = new PartSettings { Part = ShapePart.Edges, Color = Red };

        // Act
        var opaqueCount = CountPixels(definition, part);
        var transparentCount = CountPixels(definition, part, transparencyPercent: 100);

        // Assert
        await Assert.That(opaqueCount).IsLessThan(transparentCount);
    }

    [Test]
    public async Task Render_SideOfTriangleInsideFace_IsPalerThanEdge()
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.Face);
        var settings = new ShapeSettings { TransparencyPercent = 0 }
            .WithPart(new PartSettings { Part = ShapePart.Mesh, Color = Red })
            .WithPart(new PartSettings { Part = ShapePart.Normals, IsVisible = false });

        // Act
        var pixels = ReadPixels(definition, settings, DetailsWidth);
        var center = pixels.Index().Where(static pixel => IsInCenter(pixel.Index % DetailsWidth, pixel.Index / DetailsWidth)).Select(static pixel => pixel.Item).ToArray();

        // Assert
        await Assert.That(pixels).Contains(Color.Parse(Red));
        await Assert.That(center).DoesNotContain(Color.Parse(Red));
        await Assert.That(center.Distinct().Count()).IsGreaterThan(1);

        // The diagonal of the face goes through the center of the drawing
        static bool IsInCenter(int column, int row) => Math.Abs(column - DetailsWidth / 2) < 10 && Math.Abs(row - DetailsWidth * 3 / 8) < 10;
    }

    [Test]
    [Arguments(1)]
    [Arguments(1.25)]
    [Arguments(1.5)]
    [Arguments(2)]
    public async Task Render_ScaledScreen_DrawsSurfaceBetweenEdges(double renderScaling)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.Solid);
        var settings = new ShapeSettings { TransparencyPercent = 0 }
            .WithPart(new PartSettings { Part = ShapePart.Surface, Color = Red })
            .WithPart(new PartSettings { Part = ShapePart.Edges, Color = Blue });
        var window = new Window
        {
            Width = DetailsWidth,
            Height = DetailsWidth,
            Content = new ShapeDrawing
            {
                Picture = ShapePicture.Create(definition.Sample),
                ShapeStyle = definition.CreateStyle(settings)
            }
        };

        // Act
        window.Show();
        window.SetRenderScaling(renderScaling);
        using var frame = window.CaptureRenderedFrame()!;
        window.Close();

        // Assert
        var pixels = frame.ReadPixels();
        var surface = FindBounds(static color => color is { R: > 100, G: 0, B: 0 });
        var edges = FindBounds(static color => color == Color.Parse(Blue));

        // The outline has a width of 2 units, and its smooth border covers one more
        var tolerance = (int)Math.Ceiling(3 * renderScaling);

        using (Assert.Multiple())
        {
            await Assert.That(frame.PixelSize.Width).IsEqualTo((int)(DetailsWidth * renderScaling));
            await Assert.That(surface.Left).IsEqualTo(edges.Left).Within(tolerance);
            await Assert.That(surface.Top).IsEqualTo(edges.Top).Within(tolerance);
            await Assert.That(surface.Right).IsEqualTo(edges.Right).Within(tolerance);
            await Assert.That(surface.Bottom).IsEqualTo(edges.Bottom).Within(tolerance);
        }

        (int Left, int Top, int Right, int Bottom) FindBounds(Func<Color, bool> isMatch)
        {
            var places = pixels.Index().Where(pixel => isMatch(pixel.Item)).Select(pixel => (Column: pixel.Index % frame.PixelSize.Width, Row: pixel.Index / frame.PixelSize.Width)).ToArray();

            return (places.Min(static place => place.Column), places.Min(static place => place.Row), places.Max(static place => place.Column), places.Max(static place => place.Row));
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Render_ChangedSetting_ChangesPicture([MatrixMethod<ShapeDrawingTests>(nameof(ReadChanges))] SettingChange change, [Matrix(DetailsWidth, TileWidth)] int width)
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
    [Arguments(ShapeKind.Curve, DetailsWidth)]
    [Arguments(ShapeKind.Curve, TileWidth)]
    [Arguments(ShapeKind.CurveLoop, DetailsWidth)]
    [Arguments(ShapeKind.CurveLoop, TileWidth)]
    public async Task Render_Tube_HasCompletePixelsOnBothSidesOfCurve(ShapeKind kind, int width)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);
        var settings = new ShapeSettings { TransparencyPercent = 0 }
            .WithPart(new PartSettings { Part = ShapePart.Surface, Color = Red })
            .WithPart(new PartSettings { Part = ShapePart.Direction, IsVisible = false });

        // Act
        var pixels = ReadPixels(definition, settings, width);
        var columns = pixels.Index().GroupBy(pixel => pixel.Index % width, static pixel => pixel.Item).Where(static column => column.Any(static pixel => pixel.A > 0)).ToArray();
        var completeColumns = columns.Where(static column => column.Count(static pixel => pixel == Color.Parse(Red)) >= 2).ToArray();

        // Assert
        // The ends and the corners of the curve have less than two complete pixels in at most 5 % of the columns
        await Assert.That(completeColumns.Length).IsGreaterThan(columns.Length * 9 / 10);
    }

    [Test]
    [MatrixDataSource]
    public async Task Render_ChangedSetting_ChangesPreview([MatrixMethod<ShapeDrawingTests>(nameof(ReadPreviewChanges))] SettingChange change, [Matrix(NarrowPageWidth, WidePageWidth)] int width)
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
    public async Task Render_ChangedSize_PreservesSample([MatrixMethod<ShapeDrawingTests>(nameof(ReadSizeChanges))] SettingChange change, [Matrix(DetailsWidth, TileWidth)] int width)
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
    public async Task Render_LargestSizes_HasSpaceToBorder([MatrixMethod<ShapeDrawingTests>(nameof(ReadKinds))] ShapeKind kind, [Matrix(NarrowPageWidth, WidePageWidth)] int width)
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
                    yield return new SettingChange(definition.Kind, $"{part.Part} color", settings => settings.WithPart(settings.GetPart(part.Part) with { Color = Red }));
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
        var drawing = new ShapeDrawing
        {
            Picture = ShapePicture.Create(definition.Sample),
            ShapeStyle = definition.CreateStyle(settings)
        };

        return drawing.ReadPixels(new PixelSize(width, width * 3 / 4));
    }

    private static Color[] ReadPreview(ShapeDefinition definition, ShapeSettings settings, int width)
    {
        var drawing = new ShapeDrawing
        {
            Picture = definition.CreatePreview(settings),
            ShapeStyle = definition.CreateStyle(settings)
        };

        return drawing.ReadPixels(new PixelSize(width, PageHeight));
    }

    internal sealed record SettingChange(ShapeKind Kind, string Name, Func<ShapeSettings, ShapeSettings> Apply)
    {
        public override string ToString()
        {
            return $"{Kind}: {Name}";
        }
    }
}
