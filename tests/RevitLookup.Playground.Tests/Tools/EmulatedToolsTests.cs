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
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Playground.Tests.Tools;

internal sealed class EmulatedToolsTests
{
    [Test]
    [Arguments(2021, "21.0.0.0", "DefaultDomain", "mscorlib")]
    [Arguments(2025, "25.4.60.0", "Default", "System.Private.CoreLib")]
    [Arguments(2027, "27.4.0.0", "Default", "System.Private.CoreLib")]
    public async Task GetModules_RevitVersion_ReturnsItsRuntime(int revitVersion, string expectedVersion, string expectedContext, string expectedLibrary, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var result = await connection.Client.Tools.GetModulesAsync(cancellationToken);
        var revitApi = result.Modules.Single(static module => module.Name == "RevitAPI");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(revitApi.Version).IsEqualTo(expectedVersion);
            await Assert.That(revitApi.LoadContext).IsEqualTo(expectedContext);
            await Assert.That(result.Modules.Any(module => module.Name == expectedLibrary)).IsTrue();
            await Assert.That(result.Modules.Where(static module => module.Name == "Newtonsoft.Json").Select(static module => module.Version).Distinct()).IsEquivalentTo(["13.0.0.0", "12.0.0.0"]);
        }
    }

    [Test]
    public async Task WriteConfiguration_ChangedEntry_IsInNextResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var configuration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);
        ConfigurationEntry[] entries = [configuration.Entries[0] with { Value = "1" }, .. configuration.Entries.Skip(1)];

        // Act
        await connection.Client.Tools.WriteConfigurationAsync(new WriteConfigurationRequest { Entries = entries }, cancellationToken);
        var changedConfiguration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(configuration.Path).EndsWith(@"Autodesk Revit 2027\Revit.ini");
            await Assert.That(configuration.Entries.Any(static entry => !entry.IsEnabled)).IsTrue();
            await Assert.That(changedConfiguration.Entries).IsEquivalentTo(entries);
        }
    }

    [Test]
    [Arguments(2023, false)]
    [Arguments(2024, true)]
    public async Task GetConfiguration_RevitVersion_ContainsThemeSince2024(int revitVersion, bool hasTheme, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var configuration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);

        // Assert
        await Assert.That(configuration.Entries.Any(static entry => entry.Name == "UIThemeSwitch")).IsEqualTo(hasTheme);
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
        await Assert.That(messages.Objects.Count).IsEqualTo(6);
        await Assert.That(messages.Objects.Select(static message => message.Type).Distinct()).IsEquivalentTo(["Autodesk.Revit.DB.FailureMessage"]);
    }

    [Test]
    public async Task RunAction_CommandOfRevit_BlocksNextRequests(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var command = await connection.OpenAsync("Commands[\"ArchitecturalWall\"]", cancellationToken);

        // Act
        await connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = command.ObjectId, ActionId = command.Actions.Single().Id }, cancellationToken);

        // Assert
        await Assert.That(connection.Addin.Revit.WaitReason).IsEqualTo(WaitReason.CommandActive);
    }

    [Test]
    public async Task RunAction_DeleteElement_DeletesIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var room = await connection.OpenAsync("675211", cancellationToken);

        // Act
        await connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = room.ObjectId, ActionId = "delete" }, cancellationToken);
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = room.ObjectId, ActionId = "delete" }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new ObjectDeletedError());
    }

    [Test]
    public async Task RunAction_UnknownCommand_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var room = await connection.OpenAsync("675211", cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = room.ObjectId, ActionId = "explode" }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "explode" });
    }
}
