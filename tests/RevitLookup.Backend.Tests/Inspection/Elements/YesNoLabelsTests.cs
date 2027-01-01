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

using RevitLookup.Backend.Inspection.Elements;

namespace RevitLookup.Backend.Tests.Inspection.Elements;

internal sealed class YesNoLabelsTests
{
    [Test]
    [Arguments("Yes/No", "Yes", "No")]
    [Arguments("Ja/Nein", "Ja", "Nein")]
    [Arguments("Ja / Nein", "Ja", "Nein")]
    [Arguments("Boolean", "Yes", "No")]
    [Arguments("Yes/", "Yes", "No")]
    public async Task Parse_Label_ReturnsLabels(string label, string expectedYes, string expectedNo)
    {
        await Assert.That(YesNoLabels.Parse(label)).IsEqualTo(new YesNoLabels(expectedYes, expectedNo));
    }

    [Test]
    [Arguments("Ja", 1)]
    [Arguments("Nein", 0)]
    [Arguments("Yes", null)]
    public async Task FindNumber_Label_ReturnsStoredNumber(string label, int? expectedNumber)
    {
        await Assert.That(new YesNoLabels("Ja", "Nein").FindNumber(label)).IsEqualTo(expectedNumber);
    }
}
