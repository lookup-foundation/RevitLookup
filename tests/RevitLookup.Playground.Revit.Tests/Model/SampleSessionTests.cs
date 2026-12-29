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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.RevitApi;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class SampleSessionTests
{
    [Test]
    [Arguments(ModelSize.Empty, "Project1", "Project2")]
    [Arguments(ModelSize.Medium, "Snowdon Towers Sample Architectural.rvt", "Project1")]
    public async Task OpenNewProject_ModelSize_HasNextNameOfRevit(ModelSize modelSize, string expectedName, string expectedProjectName)
    {
        // Arrange
        var session = new SampleSession(2027, modelSize, new ApiCatalog(2027));

        // Act
        session.OpenNewProject();

        // Assert
        await Assert.That(session.Documents.Select(static document => document.Name)).IsEquivalentTo([expectedName, expectedProjectName], CollectionOrdering.Matching);
    }
}
