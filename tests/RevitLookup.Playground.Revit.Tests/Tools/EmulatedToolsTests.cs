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

using System.Text;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Playground.Revit.Tests.Tools;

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
    public async Task GetModules_SeveralAddins_ReturnsTheirCopiesOfOneAssembly(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var result = await connection.Client.Tools.GetModulesAsync(cancellationToken);
        var copies = result.Modules.Where(static module => module.Name == "Newtonsoft.Json");

        // Assert
        await Assert.That(copies.Select(static module => (module.LoadContext, module.FullName))).IsEquivalentTo(
        [
            ("Default", "Newtonsoft.Json, Version=13.0.0.0, Culture=neutral, PublicKeyToken=30ad4fe6b2a6aeed"),
            ("Dynamo", "Newtonsoft.Json, Version=13.0.0.0, Culture=neutral, PublicKeyToken=30ad4fe6b2a6aeed"),
            ("Office Tools", "Newtonsoft.Json, Version=13.0.0.0, Culture=neutral, PublicKeyToken=30ad4fe6b2a6aeed"),
            ("Batch Print", "Newtonsoft.Json, Version=12.0.0.0, Culture=neutral, PublicKeyToken=30ad4fe6b2a6aeed")
        ]);
    }

    [Test]
    [Arguments(2021, 3343, 1078, "SpecTypeId,SymbolTypeId,UnitTypeId")]
    [Arguments(2027, 3846, 1222, "DisciplineTypeId,GroupTypeId,ParameterTypeId,SpecTypeId,SymbolTypeId,UnitTypeId")]
    public async Task GetIdentifiers_RevitVersion_ReturnsItsNames(int revitVersion, int expectedParameterCount, int expectedCategoryCount, string expectedClasses, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var result = await connection.Client.Tools.GetIdentifiersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((result.Classes[0].Name, result.Classes[0].Identifiers.Count)).IsEqualTo(("BuiltInParameter", expectedParameterCount));
            await Assert.That((result.Classes[1].Name, result.Classes[1].Identifiers.Count)).IsEqualTo(("BuiltInCategory", expectedCategoryCount));
            await Assert.That(string.Join(",", result.Classes.Skip(2).Select(static item => item.Name))).IsEqualTo(expectedClasses);
            await Assert.That(result.Classes.SelectMany(static item => item.Identifiers).All(static identifier => identifier.Label is null)).IsTrue();
        }
    }

    [Test]
    [Arguments("BuiltInParameter", "ALL_MODEL_MARK", "-1001203", "Mark")]
    [Arguments("BuiltInParameter", "DOOR_NUMBER", "-1001203", "Mark")]
    [Arguments("BuiltInParameter", "INVALID", "-1", null)]
    [Arguments("BuiltInCategory", "OST_Walls", "-2000011", "Walls")]
    [Arguments("UnitTypeId", "Millimeters", "autodesk.unit.unit:millimeters-1.0.0", "Millimeters")]
    [Arguments("SpecTypeId", "Boolean.YesNo", "autodesk.spec.aec:yesNo-1.0.0", "Yes/No")]
    public async Task ReadIdentifiers_Class_ReturnsValuesAndLabels(string className, string name, string expectedValue, string? expectedLabel, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var result = await connection.Client.Tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = className }, cancellationToken);

        // Assert
        await Assert.That(result.Identifiers.Single(identifier => identifier.Name == name)).IsEqualTo(new ApiIdentifier { Name = name, Value = expectedValue, Label = expectedLabel });
    }

    [Test]
    public async Task ReadIdentifiers_UnknownClass_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tools.ReadIdentifiersAsync(new ReadIdentifiersRequest { Class = "PostableCommand" }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "PostableCommand" });
    }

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
    public async Task Open_IdentifierWithoutObject_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.OpenAsync("BuiltInCategory.INVALID", cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "BuiltInCategory.INVALID" });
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
    public async Task GetConfiguration_ReturnsFilesInTheFormatOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var configuration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);
        var file = await File.ReadAllBytesAsync(configuration.Path, cancellationToken);
        var defaultFile = await File.ReadAllBytesAsync(configuration.DefaultPath, cancellationToken);
        var journals = Directory.GetFiles(Path.GetDirectoryName(configuration.JournalPath)!).Order().ToArray();
        var previousJournal = await File.ReadAllTextAsync(journals[0], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(configuration.Path).EndsWith(Path.Combine("Autodesk Revit 2027", "Revit.ini"));
            await Assert.That(configuration.DefaultPath).EndsWith(Path.Combine("RVT 2027", "UserDataCache", "Revit.ini"));
            await Assert.That(file.AsSpan().StartsWith(Encoding.Unicode.Preamble)).IsTrue();
            await Assert.That(Encoding.Unicode.GetString(file)).Contains("[Graphics]\r\nUseGraphicsHardware=1\r\nAntiAliasing=1\r\n");
            await Assert.That(Encoding.Unicode.GetString(file)).Contains("\r\n;EnableWindowDpiScaling=0\r\n");
            await Assert.That(Encoding.Unicode.GetString(defaultFile)).Contains("\r\nAntiAliasing=0\r\n");
            await Assert.That(journals.Length).IsEqualTo(2);
            await Assert.That(journals[1]).IsEqualTo(configuration.JournalPath);
            await Assert.That(previousJournal).Contains("' [Jrn.SessionOptions] Rvt.Attr.AutoCam.GlobeInitialVisibility: 0 Rvt.Attr.AutoCam.ShowCompass: 0 ");
        }
    }

    [Test]
    public async Task GetConfiguration_ChangedFile_IsTheSameInTheNextResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var configuration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);
        await File.WriteAllTextAsync(configuration.Path, "[Graphics]", cancellationToken);

        // Act
        var nextConfiguration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);

        // Assert
        await Assert.That(nextConfiguration).IsEqualTo(configuration);
        await Assert.That(await File.ReadAllTextAsync(nextConfiguration.Path, cancellationToken)).IsEqualTo("[Graphics]");
    }

    [Test]
    public async Task Dispose_CreatedFiles_DeletesThem(CancellationToken cancellationToken)
    {
        // Arrange
        var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var configuration = await connection.Client.Tools.GetConfigurationAsync(cancellationToken);

        // Act
        connection.Dispose();

        // Assert
        await Assert.That(File.Exists(configuration.Path)).IsFalse();
        await Assert.That(File.Exists(configuration.DefaultPath)).IsFalse();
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
        var text = await File.ReadAllTextAsync(configuration.Path, cancellationToken);

        // Assert
        await Assert.That(text.Contains("UIThemeSwitch", StringComparison.Ordinal)).IsEqualTo(hasTheme);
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
        await Assert.That((error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([room.ObjectId]);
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
