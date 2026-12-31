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
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Playground.Tests.Revit.Tools;

internal sealed class EmulatedToolsTests
{
    [Test]
    [Arguments("BuiltInParameter.ALL_MODEL_MARK", "Autodesk.Revit.DB.Parameter", "Mark")]
    [Arguments("BuiltInCategory.OST_Walls", "Autodesk.Revit.DB.Category", "Walls")]
    [Arguments("UnitTypeId.Millimeters", "Autodesk.Revit.DB.ForgeTypeId", "autodesk.unit.unit:millimeters-1.0.0")]
    [Arguments("SpecTypeId.Boolean.YesNo", "Autodesk.Revit.DB.ForgeTypeId", "autodesk.spec.aec:yesNo-1.0.0")]
    public async Task Open_Identifier_ReturnsItsObject(string path, string expectedType, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var result = await connection.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That((result.Type, result.Name, result.Path)).IsEqualTo((expectedType, expectedName, path));
    }

    [Test]
    [Arguments("BuiltInParameter.ALL_MODEL_MARK", false)]
    [Arguments("UnitTypeId.Millimeters", true)]
    public async Task Open_IdentifierWithoutDocument_RequiresItOnlyForParametersAndCategories(string path, bool canOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);

        // Act
        Func<Task> open = () => connection.OpenAsync(path, cancellationToken);

        // Assert
        if (canOpen)
        {
            await Assert.That(open).ThrowsNothing();
        }
        else
        {
            await Assert.That(await ContractAssertions.AssertRejectedAsync(open)).IsEqualTo(new DocumentClosedError());
        }
    }

    [Test]
    public async Task RunAction_PerformanceRule_ReturnsMessages(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var rule = await connection.OpenAsync("Rules[\"Overlapping walls\"]", cancellationToken);

        // Act
        var result = await connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = rule.ObjectId, ActionId = rule.Actions.Single().Id }, cancellationToken);
        var messages = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = result.ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(messages.Objects).IsNotEmpty();
        await Assert.That(messages.Objects.Select(static message => message.Type).Distinct()).IsEquivalentTo(["Autodesk.Revit.DB.FailureMessage"]);
    }

    [Test]
    public async Task RunAction_RolledBackDeletion_FailsWithTheCancellation(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var room = await connection.OpenAsync("675211", cancellationToken);
        connection.Addin.Revit.Session.ShouldRejectTransactions = true;

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = room.ObjectId, ActionId = "delete" }, cancellationToken));
        var remainingRoom = await connection.OpenAsync("675211", cancellationToken);

        // Assert
        await Assert.That((error as RevitRejectedError)?.Messages).IsEquivalentTo(["The command is canceled in Revit."]);
        await Assert.That(remainingRoom.Element).IsEqualTo(room.Element);
    }

    [Test]
    public async Task RunAction_DisabledRule_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var rule = await connection.OpenAsync("Rules[\"Large imported CAD files\"]", cancellationToken);
        var action = rule.Actions.Single();

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = rule.ObjectId, ActionId = action.Id }, cancellationToken));

        // Assert
        await Assert.That(action.CanExecute).IsFalse();
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = action.Id });
    }
}
