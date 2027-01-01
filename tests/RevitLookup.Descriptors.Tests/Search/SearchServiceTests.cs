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
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Search;

internal sealed class SearchServiceTests : ActiveDocumentTest
{
    [Test]
    [Arguments("Length = 3048", 1)]
    [Arguments("CURVE_ELEM_LENGTH > 3047", 1)]
    [Arguments("Length > 3048", 0)]
    [Arguments("Length < 11", 0)]
    public async Task Find_LengthInMetricProject_ComparesMillimeters(string condition, int expectedCount, CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Conditions = [condition], Skip = 0, Take = 10 }, cancellationToken);

        // Assert
        await Assert.That(result.TotalCount).IsEqualTo(expectedCount);
    }

    [Test]
    [Arguments("Wall")]
    [Arguments("HostObject")]
    [Arguments("Autodesk.Revit.DB.Wall")]
    public async Task Find_Class_ReturnsDerivedElements(string className, CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Class = className, Category = Wall.Category.Name, Conditions = [], Skip = 0, Take = 10 }, cancellationToken);

        // Assert
        await Assert.That(result.Objects.Select(static foundObject => foundObject.Element!.ElementId)).IsEquivalentTo([Wall.Id.ToInt64()]);
    }

    private Task<FindElementsResult> FindAsync(FindElementsRequest request, CancellationToken cancellationToken)
    {
        return Task.Run(() => Search.FindAsync(request, cancellationToken), cancellationToken);
    }
}
