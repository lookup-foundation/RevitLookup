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

using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class LayerStyleTests
{
    private static readonly ShapeDrawing Box = ShapeDrawing.Create(new BoxModel(ModelVector.Zero, new ModelVector(1, 1, 1), AxisOffset: 0), ShapeSizes.FromStyle(new ShapeStyle { Color = "#000000", TransparencyPercent = 0 }));
    private static readonly ShapeDrawing Point = ShapeDrawing.Create(new PointModel(ModelVector.Zero), ShapeSizes.FromStyle(new ShapeStyle { Color = "#000000", TransparencyPercent = 0 }));

    [Test]
    public async Task FromStyle_StyleWithoutParts_ColorsEveryLayer()
    {
        // Arrange
        var style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 60 };

        // Act
        var styles = Box.Layers.Select(layer => LayerStyle.FromStyle(style, layer)).ToArray();

        // Assert
        await Assert.That(styles).IsEquivalentTo([
            new LayerStyle(0x1E, 0x90, 0xFF, Transparency: 0.6, IsVisible: true),
            new LayerStyle(0x1E, 0x90, 0xFF, Transparency: 0, IsVisible: true),
            new LayerStyle(0x1E, 0x90, 0xFF, Transparency: 0, IsVisible: true)
        ]).Because("lines aren't transparent");
    }

    [Test]
    [Arguments(ShapePart.Surface)]
    [Arguments(ShapePart.Edges)]
    [Arguments(ShapePart.Axes)]
    public async Task FromStyle_HiddenPart_HidesOnlyItsLayer(ShapePart hiddenPart)
    {
        // Arrange
        var style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 0, Parts = [..Box.Layers.Select(layer => new ShapePartStyle { Part = layer.Part, IsVisible = layer.Part != hiddenPart })] };

        // Act
        var hiddenParts = Box.Layers.Where(layer => !LayerStyle.FromStyle(style, layer).IsVisible).Select(layer => layer.Part);

        // Assert
        await Assert.That(hiddenParts).IsEquivalentTo([hiddenPart]);
    }

    [Test]
    public async Task FromStyle_HiddenAxisOfPoint_HidesItsPlane()
    {
        // Arrange
        var style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 0, Parts = [new ShapePartStyle { Part = ShapePart.XAxis, Color = "#1EE3FF", IsVisible = false }] };

        // Act
        var hiddenLayers = Point.Layers.Where(layer => !LayerStyle.FromStyle(style, layer).IsVisible).Select(layer => (layer.Part, layer.ColorPart));

        // Assert
        await Assert.That(hiddenLayers).IsEquivalentTo([(ShapePart.Planes, ShapePart.XAxis), (ShapePart.XAxis, ShapePart.XAxis)]);
    }

    [Test]
    [Arguments("1E90FF")]
    [Arguments("#1E90F")]
    [Arguments("#1E90FG")]
    [Arguments("# 1E90F")]
    [Arguments("")]
    public async Task FromStyle_InvalidColor_ThrowsInvalidArgument(string color)
    {
        // Arrange
        var style = new ShapeStyle { Color = color, TransparencyPercent = 0 };

        // Assert
        var exception = await Assert.That(() => LayerStyle.FromStyle(style, Box.Layers[0])).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new InvalidArgumentError { ParameterName = "Color", Message = "Enter a color, for example #0078D4." });
    }
}
