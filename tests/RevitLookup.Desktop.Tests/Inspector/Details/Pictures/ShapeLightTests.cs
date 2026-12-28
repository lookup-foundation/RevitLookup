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
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

internal sealed class ShapeLightTests
{
    private const double Tolerance = 0.001;

    private static readonly Vector3D Origin = default;
    private static readonly Vector3D X = new(1, 0, 0);
    private static readonly Vector3D Y = new(0, 1, 0);
    private static readonly Vector3D Z = new(0, 0, 1);

    [Test]
    public async Task GetTone_VisibleSidesOfBox_HaveEqualSteps()
    {
        // Act
        var top = ShapeLight.GetTone(Origin, X, Y);
        var left = ShapeLight.GetTone(Origin, X, Z);
        var right = ShapeLight.GetTone(Origin, Y, Z);

        // Assert
        await Assert.That(top - left).IsEqualTo(left - right).Within(Tolerance);
        await Assert.That(right / top).IsEqualTo(ShapeLight.DarkestTone).Within(Tolerance);
    }

    [Test]
    public async Task GetTone_OppositeOrderOfCorners_ReturnsSameTone()
    {
        // Act
        var tone = ShapeLight.GetTone(X, Y, Z);
        var oppositeTone = ShapeLight.GetTone(X, Z, Y);

        // Assert
        await Assert.That(oppositeTone).IsEqualTo(tone).Within(Tolerance);
    }
}
