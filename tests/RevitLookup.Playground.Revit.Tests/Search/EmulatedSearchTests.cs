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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Playground.Revit.Tests.Search;

internal sealed class EmulatedSearchTests
{
    [Test]
    public async Task Find_Conditions_ReturnsElementsThatMeetAll(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var request = new FindElementsRequest { Category = "Walls", Level = "Level 1", Text = "interior", Conditions = ["Length > 5000", "Structural = No"], Skip = 0, Take = 3 };

        // Act
        var result = await connection.Client.Search.FindAsync(request, cancellationToken);
        var values = await Task.WhenAll(result.Objects.Select(wall => connection.ReadAsync(wall.ObjectId, cancellationToken, "Parameters[\"Length\"]", "Parameters[\"Structural\"]", "LevelId.Name", "Name")));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects.Count).IsEqualTo(3);
            await Assert.That(result.TotalCount).IsBetween(4, 200);
            await Assert.That(values.All(static members => double.Parse(members[0].Value!.Text.Split(' ')[0]) > 5000)).IsTrue();
            await Assert.That(values.Select(static members => members[1].Value!.Text).Distinct()).IsEquivalentTo(["No"]);
            await Assert.That(values.Select(static members => members[2].Value!.Text).Distinct()).IsEquivalentTo(["Level 1"]);
            await Assert.That(values.All(static members => members[3].Value!.Text.StartsWith("Interior", StringComparison.Ordinal))).IsTrue();
        }
    }

    [Test]
    [Arguments("Length > 5000")]
    [Arguments("CURVE_ELEM_LENGTH > 5000")]
    public async Task Find_ParameterName_FindsBothNames(string condition, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var expectedCount = connection.Addin.Revit.Session.ActiveDocument!.Walls.Count(static wall => wall.LengthMillimeters > 5000);

        // Act
        var result = await connection.Client.Search.FindAsync(new FindElementsRequest { Category = "Walls", Conditions = [condition], Skip = 0, Take = 1 }, cancellationToken);

        // Assert
        await Assert.That(result.TotalCount).IsEqualTo(expectedCount);
    }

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

    [Test]
    [Arguments("OST_Walls", "Walls")]
    [Arguments("OST_Doors", "Doors")]
    public async Task Find_BuiltInCategory_EqualsGroupOfTree(string builtInCategory, string groupName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var groups = await connection.GetGroupsAsync(cancellationToken);
        var group = groups.Single(row => row.Name == groupName);

        // Act
        var result = await connection.Client.Search.FindAsync(new FindElementsRequest { Category = builtInCategory, Conditions = [], Skip = 0, Take = int.MaxValue }, cancellationToken);

        // Assert
        await Assert.That(result.Objects.Select(static item => item.Element!.ElementId)).IsEquivalentTo(await ReadElementIdsAsync(group));

        return;

        async Task<IEnumerable<long>> ReadElementIdsAsync(TreeRow row)
        {
            var children = await connection.GetChildrenAsync(row, cancellationToken);
            var elements = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [.. children.Where(static child => child.ChildCount == 0).Select(static child => child.ObjectId!)] }, cancellationToken);
            var elementIds = elements.Objects.Select(static item => item.Element!.ElementId).ToList();

            foreach (var child in children.Where(static child => child.ChildCount > 0))
            {
                elementIds.AddRange(await ReadElementIdsAsync(child));
            }

            return elementIds;
        }
    }

    [Test]
    [Arguments("Length", 411)]
    [Arguments("CURVE_ELEM_LENGTH", 411)]
    [Arguments("ROOM_AREA_UNKNOWN", 0)]
    public async Task Find_Parameter_ReturnsElementsThatHaveIt(string parameter, int minimumCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var result = await connection.Client.Search.FindAsync(new FindElementsRequest { Parameter = parameter, Conditions = [], Skip = 0, Take = 0 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.TotalCount).IsGreaterThanOrEqualTo(minimumCount);
            await Assert.That(result.Objects).IsEmpty();
        }
    }

    [Test]
    public async Task Find_InvalidCondition_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Search.FindAsync(new FindElementsRequest { Conditions = ["Length"], Skip = 0, Take = 1 }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "Length" });
    }

    [Test]
    public async Task Find_NoDocument_IsRejected(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Search.FindAsync(new FindElementsRequest { Conditions = [], Skip = 0, Take = 1 }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new DocumentClosedError());
    }
}
