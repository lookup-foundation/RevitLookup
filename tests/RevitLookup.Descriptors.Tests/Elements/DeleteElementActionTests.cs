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

namespace RevitLookup.Descriptors.Tests.Elements;

internal sealed class DeleteElementActionTests : DocumentTest
{
    [Test]
    public async Task Execute_Wall_DeletesWall()
    {
        // Arrange
        var wall = CreateWall();
        var wallId = wall.Id;
        var action = RevitActions.Default.GetActions(wall).Single();

        // Act
        var canExecute = action.CanExecute(wall, Document);
        var results = action.Execute(wall, Document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(canExecute).IsTrue();
            await Assert.That(results).IsEmpty();
            await Assert.That(Document.GetElement(wallId)).IsNull();
            await Assert.That(action.CanExecute(wall, Document)).IsFalse().Because("the wall is deleted");
        }
    }

    [Test]
    public async Task CanExecute_ProjectInformation_ReturnsFalse()
    {
        // Arrange
        var projectInformation = Document.ProjectInformation;
        var action = RevitActions.Default.GetActions(projectInformation).Single();

        // Act
        var canExecute = action.CanExecute(projectInformation, Document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(action.Id).IsEqualTo("delete");
            await Assert.That(canExecute).IsFalse().Because("Revit doesn't delete the information about the project");
        }
    }
}
