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

using RevitLookup.Descriptors.Appearance;
using Color = System.Drawing.Color;

namespace RevitLookup.Descriptors.Tests.Appearance;

internal sealed class KnownColorsTests
{
    [Test]
    [Arguments(255, 0, 0, "Red")]
    [Arguments(0, 0, 0, "Black")]
    [Arguments(255, 255, 255, "White")]
    [Arguments(0, 0, 255, "Blue")]
    [Arguments(255, 255, 0, "Yellow")]
    [Arguments(0, 128, 128, "Teal")]
    public async Task GetClosestName_KnownColor_ReturnsName(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var name = KnownColors.GetClosestName(color);

        // Assert
        await Assert.That(name).IsEqualTo(expected);
    }
}
