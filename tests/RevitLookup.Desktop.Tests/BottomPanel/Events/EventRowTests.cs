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

using RevitLookup.Contracts.Events;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.BottomPanel.Events.Arguments;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events;

internal sealed class EventRowTests
{
    [Test]
    public async Task Description_ArgumentsWithoutDeclarations_ContainsNameAndSender()
    {
        // Arrange
        var savedEvent = new RecordedEvent { Name = "Autodesk.Revit.ApplicationServices.Application.DocumentSaved", RaisedAt = DateTimeOffset.UnixEpoch, ObjectId = "o:1" };
        var arguments = EventArgumentsMembers.Create([]) with { Failure = "Revit has no arguments" };

        // Act
        var row = new EventRow(savedEvent, arguments);

        // Assert
        await Assert.That(row.Description).IsEqualTo("DocumentSaved, raised by Application");
    }
}
