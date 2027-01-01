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
using RevitLookup.Desktop.Geometry.Styles.Definitions;

namespace RevitLookup.Desktop.Tests.Geometry.Styles.Definitions;

internal sealed class ColorSetTests
{
    [Test]
    [Arguments("#FFFFFF", "Light")]
    [Arguments("#C0C0C0", "Light")]
    [Arguments("#808080", "Light")]
    [Arguments("#90EE90", "Light")]
    [Arguments("#008000", "Dark")]
    [Arguments("#282828", "Dark")]
    [Arguments("#000000", "Dark")]
    public async Task Select_Background_ReturnsSetWithHigherContrast(string background, string expectedTheme)
    {
        // Act
        var colorSet = ColorSet.Select(Color.Parse(background));

        // Assert
        await Assert.That(colorSet.Theme.ToString()).IsEqualTo(expectedTheme);
    }
}
