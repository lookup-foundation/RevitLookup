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
using RevitLookup.Desktop.Appearance;

namespace RevitLookup.Desktop.Tests.Appearance;

internal sealed class AccentColorsTests
{
    [Test]
    [Arguments("#107C10")]
    [Arguments("#FFB900")]
    [Arguments("#E81123")]
    [Arguments("#767676")]
    [Arguments("#000000")]
    [Arguments("#FFFFFF")]
    public async Task CreateShades_AccentOfWindows_PreservesLightnessOfDefaultShades(string accent)
    {
        // Arrange
        var color = Color.Parse(accent);

        // Act
        var shades = AccentColors.CreateShades(color);

        // Assert
        using (Assert.Multiple())
        {
            foreach (var (shade, defaultShade) in shades.Zip(AccentColors.Default))
            {
                await Assert.That(shade.Key).IsEqualTo(defaultShade.Key);
                await Assert.That(shade.Color.ToHsl().L).IsEqualTo(defaultShade.Color.ToHsl().L).Within(0.01);
            }
        }
    }

    [Test]
    public async Task CreateShades_AccentOfWindows_TakesItsHue()
    {
        // Act
        var shades = AccentColors.CreateShades(Color.Parse("#107C10"));

        // Assert
        await Assert.That(shades.Select(shade => shade.Color)).All(color => color.G > color.R && color.G > color.B);
    }
}
