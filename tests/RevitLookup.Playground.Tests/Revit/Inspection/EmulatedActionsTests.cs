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

using Autodesk.Revit.DB;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Inspection;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedActionsTests
{
    [Test]
    public async Task Run_PerformanceAdviser_ReturnsMessagesOfDocument()
    {
        // Arrange
        var session = new SampleSession(2027);
        var document = session.OpenDocument(ModelSize.Medium).Object;
        var actions = new EmulatedActions(session);
        var adviser = PerformanceAdviser.GetPerformanceAdviser();

        // Act
        var messages = actions.Run(adviser, document);

        // Assert
        await Assert.That(messages.OfType<FailureMessage>()).IsNotEmpty();
        await Assert.That(actions.CanRun(adviser, document: null)).IsFalse();
    }
}
