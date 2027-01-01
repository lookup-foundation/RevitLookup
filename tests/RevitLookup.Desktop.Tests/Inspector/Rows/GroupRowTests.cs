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

using RevitLookup.Desktop.Inspector.Rows;

namespace RevitLookup.Desktop.Tests.Inspector.Rows;

internal sealed class GroupRowTests
{
    [Test]
    [Arguments("Wall", 23, false, "23 members")]
    [Arguments("Wall", 1, false, "1 member")]
    [Arguments("Pinned", 1204, false, "1,204 members")]
    [Arguments("All members", 63, false, "63")]
    [Arguments("Structural", 5, true, "5 parameters")]
    [Arguments("IFC Parameters", 7, true, "7")]
    public async Task CountText_Rows_NamesThemOnce(string name, int count, bool areParameters, string expectedText)
    {
        // Act
        var group = CreateGroup(name, count, areParameters ? RowCountFormat.Parameter : RowCountFormat.Member);

        // Assert
        await Assert.That(group.CountText).IsEqualTo(expectedText);
    }

    [Test]
    public async Task IsSame_OtherKindOfRows_ReturnsFalse()
    {
        // Arrange
        var group = CreateGroup("Structural", count: 5, RowCountFormat.Parameter);

        // Assert
        await Assert.That(group.IsSame(CreateGroup("Structural", count: 5, RowCountFormat.Parameter))).IsTrue();
        await Assert.That(group.IsSame(CreateGroup("Structural", count: 5, RowCountFormat.Member))).IsFalse();
    }

    private static GroupRow CreateGroup(string name, int count, RowCountFormat countFormat)
    {
        return new GroupRow(name, count, countFormat, isExpanded: true, static _ => { });
    }
}
