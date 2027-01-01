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

using RevitLookup.Cli.Inspection;

namespace RevitLookup.Cli.Tests.Inspection;

internal sealed class PathTextTests
{
    [Test]
    [Arguments("850211.WallType.Width", "850211.WallType", "Width")]
    [Arguments("850211.GetMaterialIds()", "850211", "GetMaterialIds()")]
    [Arguments("850211.GetLayers()[0]", "850211.GetLayers()", "[0]")]
    [Arguments("850211.GetLayers()[0].Width", "850211.GetLayers()[0]", "Width")]
    [Arguments("850211.WallType.Parameters[\"Mark No. [1]\"]", "850211.WallType", "Parameters[\"Mark No. [1]\"]")]
    [Arguments("850211.Parameters[\"Mark\"].Definition", "850211.Parameters[\"Mark\"]", "Definition")]
    [Arguments("850211.Parameters[\"Studs at 16\\\"\"]", "850211", "Parameters[\"Studs at 16\\\"\"]")]
    [Arguments("850211.Parameters[\"A\\\\\"].Definition", "850211.Parameters[\"A\\\\\"]", "Definition")]
    [Arguments("731204.GetLinkDocument().850211.Width", "731204.GetLinkDocument().850211", "Width")]
    public async Task TrySplit_PathWithMember_SplitsBeforeLastMember(string path, string expectedOwner, string expectedMember)
    {
        // Act
        var isSplit = PathText.TrySplit(path, out var ownerPath, out var memberPath);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isSplit).IsTrue();
            await Assert.That(ownerPath).IsEqualTo(expectedOwner);
            await Assert.That(memberPath).IsEqualTo(expectedMember);
        }
    }

    [Test]
    public async Task TrySplit_Element_ReturnsFalse()
    {
        await Assert.That(PathText.TrySplit("850211", out _, out _)).IsFalse();
    }

    [Test]
    public async Task SplitList_CommaInKey_SplitsBetweenMembers()
    {
        await Assert.That(PathText.SplitList("Name, Parameters['Width, inner'],Parameters[\"Mark\"],,Name")).IsEquivalentTo(["Name", "Parameters['Width, inner']", "Parameters[\"Mark\"]"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}
