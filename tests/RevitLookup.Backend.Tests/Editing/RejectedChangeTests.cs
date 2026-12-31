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

using RevitLookup.Backend.Editing;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Tests.Editing;

internal sealed class RejectedChangeTests
{
    [Test]
    public async Task CreateRollbackException_WithoutErrors_StatesCancellation()
    {
        // Act
        var exception = RejectedChange.CreateRollbackException([]);

        // Assert
        await Assert.That(((RevitRejectedError)exception.Error).Messages).IsEquivalentTo(["The change is canceled in Revit."]);
    }

    [Test]
    public async Task CreateRollbackException_WithErrors_StatesOnlyThem()
    {
        // Arrange
        IReadOnlyList<string> errors = ["Can't delete the last level.", "The walls overlap."];

        // Act
        var exception = RejectedChange.CreateRollbackException(errors);

        // Assert
        await Assert.That(((RevitRejectedError)exception.Error).Messages).IsEquivalentTo(errors);
    }
}
