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

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using RevitLookup.Desktop.Inspector.Details;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[TestExecutor<HeadlessTestExecutor>]
internal sealed class DetailsConvertersTests
{
    [Test]
    [Arguments("0' - 2 3/8\" × 44' - 7 7/16\" × 9' - 6 3/16\"", "0' - 2 3/8\" ×|44' - 7 7/16\" ×|9' - 6 3/16\"")]
    [Arguments("2' - 9 1/8\" × 1' - 11 3/8\"", "2' - 9 1/8\" ×|1' - 11 3/8\"")]
    [Arguments("60 × 13600 × 2900 mm", "60 ×|13600 ×|2900|mm")]
    [Arguments("136.80930139638123 SF", "136.80930139638123|SF")]
    [Arguments("Autodesk.Revit.DB.Architecture.Room", "Autodesk.|Revit.|DB.|Architecture.|Room")]
    public async Task BreakableText_EachWidth_StartsLineWithCompletePart(string text, string separatedParts)
    {
        // Arrange
        var parts = separatedParts.Split('|');
        var minWidth = (int)Math.Ceiling(parts.Max(static part => Measure(part, double.PositiveInfinity).DesiredSize.Width));
        var maxWidth = (int)Math.Ceiling(Measure(text, double.PositiveInfinity).DesiredSize.Width);

        // Act
        var lines = Enumerable.Range(minWidth, maxWidth - minWidth).SelectMany(width => GetLines(Measure(text, width))).ToArray();

        // Assert
        await Assert.That(lines.Where(line => !parts.Any(part => line.StartsWith(part, StringComparison.Ordinal)))).IsEmpty();
    }

    [Test]
    public async Task RemoveLineBreaks_BreakableText_ReturnsOriginalText()
    {
        // Arrange
        const string text = "0' - 2 3/8\" × 44' - 7 7/16\", 0.5 SF, Autodesk.Revit.DB.Wall";

        // Act
        var originalText = DetailsConverters.RemoveLineBreaks(Measure(text, double.PositiveInfinity).Text!);

        // Assert
        await Assert.That(originalText).IsEqualTo(text);
    }

    private static IEnumerable<string> GetLines(TextBlock textBlock)
    {
        return textBlock.TextLayout.TextLines.Select(line => DetailsConverters.RemoveLineBreaks(string.Concat(textBlock.Text!.Skip(line.FirstTextSourceIndex).Take(line.Length))));
    }

    private static TextBlock Measure(string text, double width)
    {
        var breakableText = DetailsConverters.BreakableText.Convert(text, typeof(string), parameter: null, CultureInfo.InvariantCulture);
        var textBlock = new TextBlock { Text = (string)breakableText!, TextWrapping = TextWrapping.Wrap };
        textBlock.Measure(new Size(width, double.PositiveInfinity));

        return textBlock;
    }
}
