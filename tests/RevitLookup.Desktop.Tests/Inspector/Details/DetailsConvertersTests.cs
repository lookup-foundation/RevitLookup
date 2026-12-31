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
using System.Text.RegularExpressions;
using RevitLookup.Desktop.Inspector.Details;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

internal sealed class DetailsConvertersTests
{
    [Test]
    [Arguments("0' - 2 3/8\" × 44' - 7 7/16\" × 9' - 6 3/16\"", "0' - 2 3/8\" ×|44' - 7 7/16\" ×|9' - 6 3/16\"")]
    [Arguments("2' - 9 1/8\" × 1' - 11 3/8\"", "2' - 9 1/8\" ×|1' - 11 3/8\"")]
    [Arguments("60 × 13600 × 2900 mm", "60 ×|13600 ×|2900|mm")]
    [Arguments("136.80930139638123 SF", "136.80930139638123|SF")]
    [Arguments("Autodesk.Revit.DB.Architecture.Room", "Autodesk.|Revit.|DB.|Architecture.|Room")]
    public async Task BreakableText_NumbersAndNames_BreaksOnlyBetweenCompleteParts(string text, string expectedParts)
    {
        // Act
        var parts = Regex.Split(Convert(text), "(?<=\u200B)|(?<= )(?!\u2060)").Select(static part => DetailsConverters.RemoveLineBreaks(part).TrimEnd());

        // Assert
        await Assert.That(parts).IsEquivalentTo(expectedParts.Split('|'), CollectionOrdering.Matching);
    }

    [Test]
    public async Task RemoveLineBreaks_BreakableText_ReturnsOriginalText()
    {
        // Arrange
        const string text = "0' - 2 3/8\" × 44' - 7 7/16\", 0.5 SF, Autodesk.Revit.DB.Wall";

        // Act
        var originalText = DetailsConverters.RemoveLineBreaks(Convert(text));

        // Assert
        await Assert.That(originalText).IsEqualTo(text);
    }

    private static string Convert(string text)
    {
        return (string)DetailsConverters.BreakableText.Convert(text, typeof(string), parameter: null, CultureInfo.InvariantCulture)!;
    }
}
