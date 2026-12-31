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

namespace RevitLookup.Playground.Tests.Revit.Search;

internal sealed class EmulatedSearchTests
{
    [Test]
    [Arguments("Wall", 412)]
    [Arguments("Autodesk.Revit.DB.HostObject", 821)]
    [Arguments("all", 0)]
    public async Task Find_Class_IncludesDerivedClasses(string className, int expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var result = await connection.Client.Search.FindAsync(new FindElementsRequest { Class = className, Conditions = [], Skip = 0, Take = 1 }, cancellationToken);

        // Assert
        await Assert.That(result.TotalCount).IsEqualTo(expectedCount);
    }

    [Test]
    public async Task Find_BuiltInParameter_ReturnsSameElementsAsName(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var byName = await connection.Client.Search.FindAsync(new FindElementsRequest { Conditions = ["Unconnected Height > 3000"], Skip = 0, Take = 1 }, cancellationToken);
        var byBuiltInParameter = await connection.Client.Search.FindAsync(new FindElementsRequest { Conditions = ["WALL_USER_HEIGHT_PARAM > 3000"], Skip = 0, Take = 1 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(byName.TotalCount).IsGreaterThan(0);
            await Assert.That(byBuiltInParameter.TotalCount).IsEqualTo(byName.TotalCount);
        }
    }
}
