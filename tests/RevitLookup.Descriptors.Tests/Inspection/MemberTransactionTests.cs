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

using Autodesk.Revit.Exceptions;
using RevitLookup.Inspection.Members;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class MemberTransactionTests : DocumentTest
{
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Run_ResultOfCall_DecidesOnTheChange(bool isSuccessful)
    {
        // Arrange
        var wall = CreateWall();

        // Act
        MemberTransaction.Run(Document, "Evaluate member", () =>
        {
            Document.Delete(wall.Id);
            return isSuccessful;
        });

        // Assert
        await Assert.That(wall.IsValidObject).IsEqualTo(!isSuccessful);
    }

    [Test]
    public async Task Delete_WithoutTransaction_ThrowsTheExceptionOfDeferredMembers()
    {
        // Arrange
        var wall = CreateWall();

        // Assert
        await Assert.That(() => Document.Delete(wall.Id)).Throws<ModificationOutsideTransactionException>();
    }
}
