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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Geometry;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DrawnShapesTests
{
    [Test]
    public async Task Look_VisibleShape_ChangesInRevitWithoutCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var options = desktop.GetOptions(ShapeKind.BoundingBox);

        // Act
        options.GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        options.GetColors(ColorSet.Light).Parts[2].IsVisible = false;
        await WaitForLookAsync(desktop, cancellationToken);

        // Assert
        var layers = desktop.VisibleShapes.Single();

        await Assert.That(layers.Where(static layer => layer.Part is ShapePart.Surface).Select(static layer => (layer.Look.Red, layer.Look.Green, layer.Look.Blue)).Distinct()).IsEquivalentTo([((byte)0x11, (byte)0x22, (byte)0x33)]);
        await Assert.That(layers.Where(static layer => layer.Part is ShapePart.Axes).Select(static layer => layer.Look.IsVisible).Distinct()).IsEquivalentTo([false]);
    }

    [Test]
    public async Task Look_SliderMovesDuringRequest_SendsOnlyLastValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var transparency = desktop.GetOptions(ShapeKind.BoundingBox).Sizes[0];
        var countBefore = desktop.Requests!.Count("geometry/draw");
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        for (var value = 0; value <= 100; value += 10)
        {
            transparency.Value = value;
            ConnectedDesktop.Settle();
        }

        var countDuringMove = desktop.Requests.Count("geometry/draw") - countBefore;
        desktop.Addin.Revit.IsDialogOpen = false;
        await WaitForLookAsync(desktop, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countDuringMove).IsEqualTo(1);
            await Assert.That(desktop.Requests.Count("geometry/draw") - countBefore).IsEqualTo(2);
            await Assert.That(desktop.VisibleShapes.Single().First(static layer => layer.Part is ShapePart.Surface).Look.Transparency).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Look_OtherKind_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var countBefore = desktop.Requests!.Count("geometry/draw");

        // Act
        desktop.GetOptions(ShapeKind.Solid).GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.Requests.Count("geometry/draw")).IsEqualTo(countBefore);
    }

    [Test]
    [Arguments(ThemeOption.Light, 1)]
    [Arguments(ThemeOption.Dark, 0)]
    public async Task Look_ColorForOtherBackground_SendsNoRequest(ThemeOption theme, int otherIndex, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = theme);
        await desktop.ShowDoorAsync(cancellationToken);
        var countBefore = desktop.Requests!.Count("geometry/draw");

        // Act
        desktop.GetOptions(ShapeKind.BoundingBox).GetColors(ColorSet.All[otherIndex]).Parts[0].Color = Color.Parse("#112233");
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.Requests.Count("geometry/draw")).IsEqualTo(countBefore);
        await Assert.That(ReadColors(desktop)).IsEqualTo(GetColors(ColorSet.All[1 - otherIndex]));
    }

    [Test]
    public async Task Look_BackgroundOfRevitChanges_HasColorsForBackground(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.ThemeOption = ThemeOption.Light);
        await desktop.ShowDoorAsync(cancellationToken);

        // Act
        var lightColors = ReadColors(desktop);
        desktop.Addin.Revit.ThemeOption = ThemeOption.Dark;
        await ConnectedDesktop.WaitAsync(() => ReadColors(desktop) != lightColors, cancellationToken);
        await WaitForLookAsync(desktop, cancellationToken);
        var darkColors = ReadColors(desktop);
        desktop.Addin.Revit.ThemeOption = ThemeOption.Light;
        await ConnectedDesktop.WaitAsync(() => ReadColors(desktop) != darkColors, cancellationToken);
        await WaitForLookAsync(desktop, cancellationToken);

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
    public async Task Look_HiddenShape_AddsNoShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        var shapes = desktop.GetService<DrawnShapes>();

        // Act
        shapes.HideAllCommand.Execute(null);
        desktop.GetOptions(ShapeKind.BoundingBox).GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        await desktop.WaitForShapesAsync(0, cancellationToken);
        await ConnectedDesktop.WaitAsync(() => !shapes.UpdateLooksCommand.IsRunning, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.VisibleShapes).IsEmpty();
        await Assert.That(shapes.Shapes).IsEmpty();
    }

    [Test]
    public async Task Look_FailedShape_IsNotDrawnAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        await desktop.ShowDoorAsync(cancellationToken);
        desktop.Addin.Revit.ShouldFailDrawing = true;
        await desktop.WaitForShapesAsync(0, cancellationToken);
        var countBefore = desktop.Requests!.Count("geometry/draw");

        // Act
        desktop.GetOptions(ShapeKind.BoundingBox).GetColors(ColorSet.Light).Parts[0].Color = Color.Parse("#112233");
        ConnectedDesktop.Settle();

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
            var look = layers.First(layer => layer.Part == part).Look;

            return Color.FromRgb(look.Red, look.Green, look.Blue);
        }
    }

    private static async Task WaitForLookAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var shapes = desktop.GetService<DrawnShapes>();
        await ConnectedDesktop.WaitAsync(() => !shapes.UpdateLooksCommand.IsRunning, cancellationToken);
    }
}
