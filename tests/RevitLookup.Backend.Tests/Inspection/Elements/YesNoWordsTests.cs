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

internal sealed class YesNoWordsTests
{
    [Test]
    [Arguments("Yes/No", "Yes", "No")]
    [Arguments("Ja/Nein", "Ja", "Nein")]
    [Arguments("Ja / Nein", "Ja", "Nein")]
    [Arguments("Boolean", "Yes", "No")]
    [Arguments("Yes/", "Yes", "No")]
    public async Task Parse_Label_ReturnsWords(string label, string expectedYes, string expectedNo)
    {
        await Assert.That(YesNoWords.Parse(label)).IsEqualTo(new YesNoWords(expectedYes, expectedNo));
    }

    [Test]
    [Arguments("Ja", 1)]
    [Arguments("Nein", 0)]
    [Arguments("Yes", null)]
    public async Task FindNumber_Word_ReturnsStoredNumber(string word, int? expectedNumber)
    {
        await Assert.That(new YesNoWords("Ja", "Nein").FindNumber(word)).IsEqualTo(expectedNumber);
    }
}
