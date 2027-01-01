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

using Avalonia.Media;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DrawnShapesTests
{
    [Test]
    public async Task Style_VisibleShape_ChangesInRevitWithoutCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var kindStyle = desktop.GetKindStyle(ShapeKind.BoundingBox);

        // Act
        kindStyle.GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        kindStyle.GetColors(ColorSet.Light).Parts[2].IsVisible = false;
        await WaitForStylesAsync(desktop, cancellationToken);

        // Assert
        var layers = desktop.VisibleShapes.Single();

        await Assert.That(layers.Where(static layer => layer.Part is ShapePart.Surface).Select(static layer => (layer.Style.Red, layer.Style.Green, layer.Style.Blue)).Distinct()).IsEquivalentTo([((byte)0x11, (byte)0x22, (byte)0x33)]);
        await Assert.That(layers.Where(static layer => layer.Part is ShapePart.Axes).Select(static layer => layer.Style.IsVisible).Distinct()).IsEquivalentTo([false]);
    }

    [Test]
    public async Task Style_SliderMovesDuringRequest_SendsOnlyLastValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var transparency = desktop.GetKindStyle(ShapeKind.BoundingBox).Sizes[0];
        var countBefore = desktop.Requests!.Count("geometry/draw");
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        for (var value = 0; value <= 100; value += 10)
        {
            transparency.Value = value;
            ConnectedDesktop.RunJobs();
        }

        var countDuringMove = desktop.Requests.Count("geometry/draw") - countBefore;
        desktop.Addin.Revit.IsDialogOpen = false;
        await WaitForStylesAsync(desktop, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countDuringMove).IsEqualTo(1);
            await Assert.That(desktop.Requests.Count("geometry/draw") - countBefore).IsEqualTo(2);
            await Assert.That(desktop.VisibleShapes.Single().First(static layer => layer.Part is ShapePart.Surface).Style.Transparency).IsEqualTo(1);
        }
    }

    [Test]
    [Arguments(ShapeKind.Solid, 0)]
    [Arguments(ShapeKind.BoundingBox, 1)]
    public async Task Style_OtherKindOrBackground_SendsNoRequest(ShapeKind kind, int setIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var countBefore = desktop.Requests!.Count("geometry/draw");

        // Act
        desktop.GetKindStyle(kind).GetColors(ColorSet.All[setIndex]).Parts[0].Color = Color.Parse("#112233");
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(desktop.Requests.Count("geometry/draw")).IsEqualTo(countBefore);
    }

    [Test]
    public async Task Style_BackgroundOfRevitChanges_HasColorsForBackground(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.Settings = new EmulatorSettings { ThemeOption = ThemeOption.Light });
        await desktop.ShowDoorAsync(cancellationToken);

        // Act
        var lightColors = ReadColors(desktop);
        desktop.Addin.Revit.Settings = new EmulatorSettings { ThemeOption = ThemeOption.Dark };
        await Polling.WaitUntilAsync(() => ReadColors(desktop) != lightColors, cancellationToken);
        await WaitForStylesAsync(desktop, cancellationToken);
        var darkColors = ReadColors(desktop);
        desktop.Addin.Revit.Settings = new EmulatorSettings { ThemeOption = ThemeOption.Light };
        await Polling.WaitUntilAsync(() => ReadColors(desktop) != darkColors, cancellationToken);
        await WaitForStylesAsync(desktop, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(lightColors).IsEqualTo(GetColors(ColorSet.Light));
            await Assert.That(darkColors).IsEqualTo(GetColors(ColorSet.Dark));
            await Assert.That(ReadColors(desktop)).IsEqualTo(lightColors);
            await Assert.That(desktop.VisibleShapes).HasSingleItem();
        }
    }

    [Test]
    public async Task Style_HiddenShape_AddsNoShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var shapes = desktop.GetService<DrawnShapes>();

        // Act
        shapes.HideAllCommand.Execute(null);
        desktop.GetKindStyle(ShapeKind.BoundingBox).GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        await desktop.WaitForShapesAsync(0, cancellationToken);
        await Polling.WaitUntilAsync(() => !shapes.UpdateStylesCommand.IsRunning, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(desktop.VisibleShapes).IsEmpty();
        await Assert.That(shapes.Shapes).IsEmpty();
    }

    [Test]
    public async Task Style_FailedShape_IsNotDrawnAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { ShouldFailDrawing = true };
        await desktop.WaitForShapesAsync(0, cancellationToken);
        var countBefore = desktop.Requests!.Count("geometry/draw");

        // Act
        desktop.GetKindStyle(ShapeKind.BoundingBox).GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(desktop.Requests.Count("geometry/draw")).IsEqualTo(countBefore);
        await Assert.That(desktop.GetService<DrawnShapes>().HasFailures).IsTrue();
    }

    private static (Color Surface, Color Edges) GetColors(ColorSet colorSet)
    {
        return (colorSet.SurfaceColor, colorSet.LineColor);
    }

    private static (Color Surface, Color Edges) ReadColors(ConnectedDesktop desktop)
    {
        var layers = desktop.VisibleShapes.Single();

        return (GetColor(ShapePart.Surface), GetColor(ShapePart.Edges));

        Color GetColor(ShapePart part)
        {
            var style = layers.First(layer => layer.Part == part).Style;

            return Color.FromRgb(style.Red, style.Green, style.Blue);
        }
    }

    private static async Task WaitForStylesAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var shapes = desktop.GetService<DrawnShapes>();
        await Polling.WaitUntilAsync(() => !shapes.UpdateStylesCommand.IsRunning, cancellationToken);
    }
}
