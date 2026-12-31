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

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedInspectionTests
{
    private const string Wall = "875211";

    [Test]
    [Arguments(2022, false)]
    [Arguments(2023, true)]
    public async Task Describe_RevitVersion_ContainsOnlyItsActions(int revitVersion, bool canSelectGeometry, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var face = await connection.OpenAsync($"{Wall}.Geometry[0][0].Faces[0]", cancellationToken);

        // Assert
        await Assert.That(face.Actions.Any(static action => action.Id == "select")).IsEqualTo(canSelectGeometry);
    }
}
