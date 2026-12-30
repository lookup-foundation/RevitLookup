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

internal sealed class ColorFormatterTests
{
    [Test]
    [Arguments(255, "#0A141E", "0a141e", "0xFF0A141E", "0.04f, 0.08f, 0.12f, 1f")]
    [Arguments(128, "#800A141E", "800a141e", "0x800A141E", "0.04f, 0.08f, 0.12f, 0.5f")]
    [Arguments(0, "#000A141E", "000a141e", "0x000A141E", "0.04f, 0.08f, 0.12f, 0f")]
    public async Task ToHexCode_ColorWithAlpha_HasAlphaOnlyIfTranslucent(int alpha, string expectedCode, string expectedHex, string expectedInteger, string expectedVector)
    {
        // Arrange
        var color = Color.FromArgb(alpha, 10, 20, 30);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ColorFormatter.ToHexCode(color)).IsEqualTo(expectedCode);
            await Assert.That(ColorFormatter.ToHex(color)).IsEqualTo(expectedHex);
            await Assert.That(ColorFormatter.ToHexInteger(color)).IsEqualTo(expectedInteger);
            await Assert.That(ColorFormatter.ToVector(color)).IsEqualTo(expectedVector);
        }
    }

    [Test]
    [Arguments(255, 0, 0, "ff0000")]
    [Arguments(0, 0, 0, "000000")]
    [Arguments(255, 255, 255, "ffffff")]
    [Arguments(10, 20, 30, "0a141e")]
    public async Task ToHex_Color_ReturnsLowercaseHex(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var hex = ColorFormatter.ToHex(color);

        // Assert
        await Assert.That(hex).IsEqualTo(expected);
    }

    [Test]
    [Arguments(255, 0, 0, "0xFFFF0000")]
    [Arguments(0, 0, 0, "0xFF000000")]
    [Arguments(255, 255, 255, "0xFFFFFFFF")]
    [Arguments(10, 20, 30, "0xFF0A141E")]
    public async Task ToHexInteger_Color_ReturnsPrefixedUppercaseHex(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var hex = ColorFormatter.ToHexInteger(color);

        // Assert
        await Assert.That(hex).IsEqualTo(expected);
    }

    [Test]
    [Arguments(255, 255, 255, "16777215")]
    [Arguments(0, 0, 0, "0")]
    [Arguments(255, 0, 0, "16711680")]
    [Arguments(10, 20, 30, "660510")]
    public async Task ToDecimal_Color_ReturnsPackedValue(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var value = ColorFormatter.ToDecimal(color);

        // Assert
        await Assert.That(value).IsEqualTo(expected);
    }

    [Test]
    [Arguments(10, 20, 30, "10, 20, 30")]
    [Arguments(0, 0, 0, "0, 0, 0")]
    [Arguments(255, 255, 255, "255, 255, 255")]
    public async Task ToRgb_Color_ReturnsCommaSeparatedComponents(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var rgb = ColorFormatter.ToRgb(color);

        // Assert
        await Assert.That(rgb).IsEqualTo(expected);
    }

    [Test]
    [Arguments(128, 128, 128, "0.5f, 0.5f, 0.5f, 1f")]
    [Arguments(255, 255, 255, "1f, 1f, 1f, 1f")]
    [Arguments(0, 0, 0, "0f, 0f, 0f, 1f")]
    [Arguments(64, 0, 255, "0.25f, 0f, 1f, 1f")]
    public async Task ToVector_Color_ReturnsNormalizedComponents(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var vector = ColorFormatter.ToVector(color);

        // Assert
        await Assert.That(vector).IsEqualTo(expected);
    }

    [Test]
    [Arguments(255, 0, 0, "0%, 100%, 100%, 0%")]
    [Arguments(0, 0, 0, "0%, 0%, 0%, 100%")]
    [Arguments(128, 128, 128, "0%, 0%, 0%, 50%")]
    public async Task ToCmyk_Color_ReturnsPercentages(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var cmyk = ColorFormatter.ToCmyk(color);

        // Assert
        await Assert.That(cmyk).IsEqualTo(expected);
    }

    [Test]
    [Arguments(255, 0, 0, "0, 100%, 50%")]
    [Arguments(0, 128, 128, "180, 100%, 25%")]
    [Arguments(255, 255, 255, "0, 0%, 100%")]
    public async Task ToHsl_Color_ReturnsDegreesAndPercentages(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var hsl = ColorFormatter.ToHsl(color);

        // Assert
        await Assert.That(hsl).IsEqualTo(expected);
    }

    [Test]
    [Arguments(255, 255, 255, "100, 0, 0")]
    [Arguments(0, 0, 0, "0, 0, 0")]
    [Arguments(255, 0, 0, "53.24, 80.09, 67.2")]
    public async Task ToCieLab_Color_ReturnsRoundedComponents(int red, int green, int blue, string expected)
    {
        // Arrange
        var color = Color.FromArgb(red, green, blue);

        // Act
        var lab = ColorFormatter.ToCieLab(color);

        // Assert
        await Assert.That(lab).IsEqualTo(expected);
    }
}
