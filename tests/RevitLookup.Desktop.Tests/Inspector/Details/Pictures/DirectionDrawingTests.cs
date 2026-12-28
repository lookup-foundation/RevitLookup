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
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DirectionDrawingTests
{
    [Test]
    [Arguments(1, 0, 0)]
    [Arguments(0, 1, 0)]
    [Arguments(0, 0, 1)]
    [Arguments(-1, 0, 0)]
    [Arguments(0.48, 0.6, 0.64)]
    [Arguments(1, -1, 1)]
    [Arguments(-1, 1, -1)]
    [Arguments(1, -1, 0.8)]
    public async Task Render_Vector_HasMorePixelsThanDotOfOrigin(double x, double y, double z)
    {
        // Act
        var count = ReadPixels(new Vector3D(x, y, z)).Count(static pixel => pixel == Colors.Red);

        // Assert
        await Assert.That(count).IsGreaterThan((int)(Math.PI * ArrowExtensions.OriginRadius * ArrowExtensions.OriginRadius));
    }

    [Test]
    public async Task Render_VectorToViewer_DiffersFromVectorAway()
    {
        // Act
        var toViewer = ReadPixels(new Vector3D(1, -1, 1));
        var away = ReadPixels(new Vector3D(-1, 1, -1));

        // Assert
        await Assert.That(toViewer.SequenceEqual(away)).IsFalse();
    }

    private static Color[] ReadPixels(Vector3D direction)
    {
        var vector = Vector3D.Normalize(direction);
        var drawing = new DirectionDrawing
        {
            Picture = new DirectionPicture { X = vector.X, Y = vector.Y, Z = vector.Z },
            AccentBrush = Brushes.Red
        };

        return drawing.ReadPixels(new PixelSize(256, 190));
    }
}
