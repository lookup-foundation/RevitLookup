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

using System.Windows.Media;
using Autodesk.RevitSamples;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class ColorValueTests
{
    private const string SamplePath = "Samples[\"Sample 1\"]";

    private readonly RevitValues _values = new(new RevitUnits());

    [Test]
    [Arguments(nameof(ColorSample.Opaque), "Autodesk.Revit.DB.Color", "#EFA7AE", new[] { "efa7ae", "0xFFEFA7AE", "239, 167, 174", "0.94f, 0.65f, 0.68f, 1f" })]
    [Arguments(nameof(ColorSample.SemiTransparent), "System.Windows.Media.Color", "#80EFA7AE", new[] { "80efa7ae", "0x80EFA7AE", "239, 167, 174", "0.94f, 0.65f, 0.68f, 0.5f" })]
    [Arguments(nameof(ColorSample.Transparent), "System.Windows.Media.Color", "#00FFFFFF", new[] { "00ffffff", "0x00FFFFFF", "255, 255, 255", "1f, 1f, 1f, 0f" })]
    public async Task Read_ColorOfSample_HasAlphaOnlyIfTranslucent(string member, string expectedType, string expectedText, string[] expectedNotations, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var value = (await connection.ReadAsync(sample.ObjectId, cancellationToken, member)).Single().Value;
        var color = await connection.OpenAsync($"{SamplePath}.{member}", cancellationToken);
        var notations = await connection.ReadAsync(color.ObjectId, cancellationToken, "HEX", "HEX int", "RGB", "VEC4");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value).IsEqualTo(new ColorValue { Hex = expectedText, Text = expectedText });
            await Assert.That((color.Type, color.Name)).IsEqualTo((expectedType, expectedText));
            await Assert.That(notations.Select(static notation => notation.Value!.Text)).IsEquivalentTo(expectedNotations, CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(nameof(ColorSample.SolidBrush), "#EFA7AE", "1")]
    [Arguments(nameof(ColorSample.TranslucentBrush), "#80EFA7AE", "0.5")]
    [Arguments(nameof(ColorSample.FrozenBrush), "#EFA7AE", "1")]
    public async Task Read_BrushWithOneColor_HasColorWithOpacityAndOpensBrush(string member, string expectedText, string expectedOpacity, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var value = (await connection.ReadAsync(sample.ObjectId, cancellationToken, member)).Single().Value;
        var brush = await connection.OpenAsync($"{SamplePath}.{member}", cancellationToken);
        var members = await connection.ReadAsync(brush.ObjectId, cancellationToken, "Color", "Opacity");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value).IsEqualTo(new ColorValue { Hex = expectedText, Text = expectedText });
            await Assert.That(brush.Type).IsEqualTo("System.Windows.Media.SolidColorBrush");
            await Assert.That(members.Select(static brushMember => brushMember.Value!.Text)).IsEquivalentTo(["#EFA7AE", expectedOpacity], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_GradientBrush_OpensBrushWithoutColor(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var sample = await connection.OpenAsync(SamplePath, cancellationToken);

        // Act
        var member = (await connection.ReadAsync(sample.ObjectId, cancellationToken, nameof(ColorSample.GradientBrush))).Single();

        // Assert
        await Assert.That(member.Value).IsTypeOf<ObjectValue>();
    }

    [Test]
    [Arguments(-1, "#00EFA7AE")]
    [Arguments(2, "#EFA7AE")]
    public async Task ConvertValue_BrushWithOpacityOutOfRange_HasNearestAlpha(double opacity, string expectedText)
    {
        // Arrange
        var brush = new SolidColorBrush(Color.FromArgb(255, 239, 167, 174)) { Opacity = opacity };

        // Act
        var value = _values.ConvertValue(brush);

        // Assert
        await Assert.That(value).IsEqualTo(new ColorValue { Hex = expectedText, Text = expectedText });
    }

    [Test]
    public async Task ConvertValue_ColorOfDotNet_HasAlphaOnlyIfTranslucent()
    {
        using (Assert.Multiple())
        {
            await Assert.That(_values.ConvertValue(System.Drawing.Color.FromArgb(239, 167, 174))).IsEqualTo(new ColorValue { Hex = "#EFA7AE", Text = "#EFA7AE" });
            await Assert.That(_values.ConvertValue(System.Drawing.Color.FromArgb(128, 239, 167, 174))).IsEqualTo(new ColorValue { Hex = "#80EFA7AE", Text = "#80EFA7AE" });
        }
    }
}
