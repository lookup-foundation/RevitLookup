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
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

internal sealed class ShapeSizingTests
{
    private static readonly ShapeSurface Square = new(ShapePart.Surface, ShapePart.Surface, [new(0, 0, 0), new(300, 0, 0), new(300, 300, 0), new(0, 0, 0), new(300, 300, 0), new(0, 300, 0)]);

    [Test]
    public async Task Apply_Extrusion_MovesSurfaceAndConnectsBorder()
    {
        // Act
        var elements = ShapeSizing.Apply([Square, new ShapeNormal(new Vector3D(150, 150, 0), new Vector3D(0, 0, 1))], CreateStyle() with { ExtrusionMillimeters = 50 });

        // Assert
        var lines = elements.OfType<ShapeEdges>().Single().Lines;

        using (Assert.Multiple())
        {
            await Assert.That(elements.OfType<ShapeSurface>().Single().Corners.All(static corner => corner.Z == 50)).IsTrue();
            await Assert.That(elements.OfType<ShapeNormal>().Single().Origin.Z).IsEqualTo(50);
            await Assert.That(lines.Count(static line => line[0].Z == 0 && line[1].Z == 0)).IsEqualTo(4);
            await Assert.That(lines.Count(static line => line[0].Z == 0 && line[1].Z == 50)).IsEqualTo(4);
        }
    }

    [Test]
    public async Task Apply_NoExtrusion_ReturnsSameSurface()
    {
        // Act
        var elements = ShapeSizing.Apply([Square], CreateStyle() with { ExtrusionMillimeters = 0 });

        // Assert
        await Assert.That(elements.Single()).IsEqualTo(Square);
    }

    [Test]
    public async Task Apply_Scale_PreservesCenter()
    {
        // Act
        var elements = ShapeSizing.Apply([Square], CreateStyle() with { ScalePercent = 200 });

        // Assert
        var corners = elements.OfType<ShapeSurface>().Single().Corners;

        await Assert.That(corners[0]).IsEqualTo(new Vector3D(-150, -150, 0));
        await Assert.That(corners[2]).IsEqualTo(new Vector3D(450, 450, 0));
    }

    [Test]
    public async Task Apply_AxisLength_ChangesPlanesAndAxes()
    {
        // Arrange
        var plane = new ShapeSurface(ShapePart.Planes, ShapePart.XAxis, [new(1, 1, 0), new(-1, 1, 0), new(-1, -1, 0)]);
        var axis = new ShapeAxis(ShapePart.XAxis, new Vector3D(1.8, 0, 0));

        // Act
        var elements = ShapeSizing.Apply([plane, axis], CreateStyle() with { AxisLengthMillimeters = 100 });

        // Assert
        await Assert.That(elements.OfType<ShapeSurface>().Single().Corners[0]).IsEqualTo(new Vector3D(100, 100, 0));
        await Assert.That(elements.OfType<ShapeAxis>().Single().End).IsEqualTo(new Vector3D(180, 0, 0));
    }

    private static ShapeStyle CreateStyle()
    {
        return new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 0 };
    }
}
