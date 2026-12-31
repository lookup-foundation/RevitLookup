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

using Autodesk.Revit.UI;
using RevitLookup.Contracts.Tools;
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Tools;

internal sealed class RevitToolsTests : ContractsTest
{
    [Test]
    public async Task RunAction_SelectWall_SelectsItInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);

        // Act
        var result = await Task.Run(() => Tools.RunActionAsync(new RunActionRequest { ObjectId = wall.ObjectId, ActionId = "select" }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(new UIDocument(Document).Selection.GetElementIds()).IsEquivalentTo([Wall.Id]);
        await Assert.That(result.ObjectIds).IsEmpty();
    }
}
