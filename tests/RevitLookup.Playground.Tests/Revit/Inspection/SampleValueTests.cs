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

using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class SampleValueTests
{
    private const string Wall = "875211";
    private const string Sample = "Samples[\"Sample 1\"]";

    [Test]
    [Arguments(Sample, "SemiTransparent", typeof(ColorValue), "#80EFA7AE")]
    [Arguments(Sample, "TranslucentBrush", typeof(ColorValue), "#80EFA7AE")]
    [Arguments(Sample, "Image", typeof(ImageValue), "64 × 32 pixels")]
    [Arguments(Wall, "Unconnected Height", typeof(QuantityValue), "4250 mm")]
    [Arguments(Wall, "Orientation", typeof(VectorValue), "-0.3420201433, -0.9396926208, 0")]
    [Arguments(Wall, "GroupId", typeof(InvalidElementIdValue), "-1")]
    [Arguments(Wall, "LevelId", typeof(ObjectValue), "Level 1, ID525211")]
    [Arguments("575211", "Color", typeof(ColorValue), "#AA5C46")]
    [Arguments($"{Wall}.GetOrderedParameters()[8].Definition", "GetDataType", typeof(ForgeTypeIdValue), "autodesk.spec.aec:length-1.0.0")]
    public async Task Read_MemberOfSample_ReturnsKindOfValue(string path, string member, Type expectedType, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var members = await connection.ReadAsync(openObject.ObjectId, cancellationToken);
        var value = members.Single(value => value.Name == member).Value;

        // Assert
        await Assert.That((value?.GetType(), value?.Text)).IsEqualTo((expectedType, expectedText));
    }
}
