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

using LookupEngine.Abstractions.Configuration;

namespace RevitLookup.Descriptors.Tests.Geometry;

internal sealed class CurveLoopDescriptorTests : DocumentTest
{
    [Test]
    public async Task Decompose_CurveLoop_HasLengthAndCurves()
    {
        // Arrange
        XYZ[] corners = [XYZ.Zero, new XYZ(2, 0, 0), new XYZ(2, 2, 0), new XYZ(0, 2, 0)];
        var curveLoop = CurveLoop.Create([..corners.Select((corner, index) => (Curve)Line.CreateBound(corner, corners[(index + 1) % corners.Length]))]);

        // Act
        var decomposition = Decompose(curveLoop);

        // Assert
        var enumerator = (IDescriptorEnumerator)decomposition.Descriptor!;
        using (Assert.Multiple())
        {
            await Assert.That(((IDescriptorMeasurer)decomposition.Descriptor!).Quantity).IsEqualTo((curveLoop.GetExactLength(), SpecTypeId.Length));
            await Assert.That(enumerator.IsEmpty).IsFalse();
            await Assert.That(ReadCurves(enumerator).Select(static curve => curve.GetEndPoint(0).ToString())).IsEquivalentTo(corners.Select(static corner => corner.ToString()));
        }
    }

    private static List<Curve> ReadCurves(IDescriptorEnumerator descriptor)
    {
        var curves = new List<Curve>();
        for (var enumerator = descriptor.Enumerator; enumerator.MoveNext();)
        {
            curves.Add((Curve)enumerator.Current!);
        }

        return curves;
    }
}
