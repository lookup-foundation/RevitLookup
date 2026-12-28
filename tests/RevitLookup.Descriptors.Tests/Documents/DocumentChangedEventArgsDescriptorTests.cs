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

using Autodesk.Revit.DB.Events;

namespace RevitLookup.Descriptors.Tests.Documents;

internal sealed class DocumentChangedEventArgsDescriptorTests : DocumentTest
{
    [Test]
    public async Task Description_CreatedLevel_NamesTransactionAndCount()
    {
        // Arrange
        string? description = null;
        Application.DocumentChanged += OnApplicationDocumentChanged;

        // Act
        try
        {
            Change(() => Level.Create(Document, elevation: 100));
        }
        finally
        {
            Application.DocumentChanged -= OnApplicationDocumentChanged;
        }

        // Assert
        await Assert.That(description).StartsWith("Prepare the model: ").And.Contains(" added");

        void OnApplicationDocumentChanged(object? sender, DocumentChangedEventArgs eventArgs)
        {
            description = Decompose(eventArgs).Description;
        }
    }
}
