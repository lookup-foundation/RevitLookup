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

using RevitLookup.Contracts.Search;

namespace RevitLookup.Contracts.Tests.Search;

internal sealed class SearchTextTests
{
    private const string UniqueId = "60f91daf-3dd7-4283-a86d-24137b73f3da-0001fd0b";

    [Test]
    [Arguments("850211", "850211")]
    [Arguments("850211 850218 850225", "850211,850218,850225")]
    [Arguments("850211, 850218; 850225", "850211,850218,850225")]
    [Arguments("850211\r\n850218\r\n850225\r\n", "850211,850218,850225")]
    [Arguments("850211\t850218\n\n850225", "850211,850218,850225")]
    [Arguments("850211 850211", "850211")]
    [Arguments("-2000011", "-2000011")]
    [Arguments("850211, Level 1", "850211")]
    [Arguments("850211 Level 1", "")]
    [Arguments("850211850211850211850211", "")]
    [Arguments("", "")]
    public async Task HasId_Separators_FindsEachId(string text, string expectedIds)
    {
        // Arrange
        long[] ids = [850211, 850218, 850225, -2000011];

        // Act
        var search = SearchText.Parse(text);

        // Assert
        await Assert.That(string.Join(",", ids.Where(search.HasId))).IsEqualTo(expectedIds);
    }

    [Test]
    [Arguments("Level 1", "Level 1", true)]
    [Arguments("level 1", "Level 10", true)]
    [Arguments("Level 1, Roof", "Roof", true)]
    [Arguments("Level 1\nRoof", "Level 2", false)]
    [Arguments("850211 Level 1", "Level 1", false)]
    [Arguments("200", "Generic - 200mm", true)]
    [Arguments("200, 300", "Generic - 200mm", false)]
    [Arguments(" ;, ", "Level 1", false)]
    public async Task MatchesName_Text_ComparesEachValue(string text, string name, bool expectedResult)
    {
        // Act
        var isMatch = SearchText.Parse(text).MatchesName(name);

        // Assert
        await Assert.That(isMatch).IsEqualTo(expectedResult);
    }

    [Test]
    [Arguments("walls", "Walls", true)]
    [Arguments("3", "3D views", false)]
    [Arguments("3D", "3D views", true)]
    public async Task MatchesGroup_Text_IgnoresNumbers(string text, string name, bool expectedResult)
    {
        // Act
        var isMatch = SearchText.Parse(text).MatchesGroup(name);

        // Assert
        await Assert.That(isMatch).IsEqualTo(expectedResult);
    }

    [Test]
    [Arguments(UniqueId, true)]
    [Arguments("60f91daf-3dd7-4283-a86d-24137b73f3da-0000000100000000", true)]
    [Arguments("60f91daf-3dd7-4283-a86d-24137b73f3da", false)]
    [Arguments("60f91daf-3dd7-4283-a86d-24137b73f3da-", false)]
    [Arguments("60f91daf-3dd7-4283-a86d-24137b73f3da-wall", false)]
    public async Task Parse_UniqueId_IsSeparateFromNames(string text, bool expectedResult)
    {
        // Act
        var search = SearchText.Parse(text);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(search.UniqueIds.Count == 1).IsEqualTo(expectedResult);
            await Assert.That(search.HasNames).IsNotEqualTo(expectedResult);
        }
    }

    [Test]
    [Arguments("2O2Fr$t4X7Zf8NOew3FNr2", true)]
    [Arguments("2O2Fr$t4X7Zf8NOew3FNr", false)]
    [Arguments("2O2Fr$t4X7Zf8NOew3FNr22", false)]
    [Arguments("Exterior - Brick on CM", false)]
    public async Task HasIfcGuid_Text_RequiresCompleteGuid(string text, bool expectedResult)
    {
        // Act
        var search = SearchText.Parse(text);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(search.HasIfcGuids).IsEqualTo(expectedResult);
            await Assert.That(search.HasIfcGuid(text)).IsEqualTo(expectedResult);
            await Assert.That(search.HasIfcGuid(text.ToLowerInvariant())).IsFalse().Because("the case distinguishes the characters of the GUID");
        }
    }
}
