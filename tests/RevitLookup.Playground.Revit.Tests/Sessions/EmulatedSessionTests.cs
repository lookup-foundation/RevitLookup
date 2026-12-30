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

using System.Threading.Channels;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Tests.Sessions;

internal sealed class EmulatedSessionTests
{
    [Test]
    [Arguments(2021, new[] { RevitCapability.UserInterface })]
    [Arguments(2022, new[] { RevitCapability.UserInterface })]
    [Arguments(2023, new[] { RevitCapability.UserInterface, RevitCapability.GeometrySelection })]
    [Arguments(2024, new[] { RevitCapability.UserInterface, RevitCapability.GeometrySelection, RevitCapability.Theme })]
    [Arguments(2025, new[] { RevitCapability.UserInterface, RevitCapability.GeometrySelection, RevitCapability.Theme, RevitCapability.Scripts })]
    [Arguments(2027, new[] { RevitCapability.UserInterface, RevitCapability.GeometrySelection, RevitCapability.Theme, RevitCapability.Scripts })]
    public async Task Initialize_RevitVersion_ReturnsItsCapabilities(int revitVersion, RevitCapability[] expectedCapabilities, CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLogger.Instance);
        using var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);

        // Act
        var result = await client.InitializeAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RevitVersion).IsEqualTo($"{revitVersion}");
            await Assert.That(result.Capabilities).IsEquivalentTo(expectedCapabilities);
            await Assert.That(result.Theme is null).IsEqualTo(!expectedCapabilities.Contains(RevitCapability.Theme));
            await Assert.That(result.Documents.Single().Name).IsEqualTo("Snowdon Towers Sample Architectural.rvt");
        }
    }

    [Test]
    [Arguments(2023, ThemeOption.Light, "#FFFFFF")]
    [Arguments(2023, ThemeOption.Dark, "#FFFFFF")]
    [Arguments(2024, ThemeOption.Light, "#FFFFFF")]
    [Arguments(2024, ThemeOption.Dark, "#000000")]
    public async Task Initialize_Theme_ReturnsBackgroundOfViews(int revitVersion, ThemeOption theme, string expectedColor, CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLogger.Instance);
        addin.Revit.ThemeOption = theme;
        using var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);

        // Act
        var result = await client.InitializeAsync(cancellationToken);

        // Assert
        await Assert.That(result.BackgroundColor).IsEqualTo(expectedColor);
    }

    [Test]
    public async Task Initialize_OpenDialog_ReportsReasonOfWaiting(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLogger.Instance);
        addin.Revit.IsDialogOpen = true;
        using var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);
        var changedState = new TaskCompletionSource<SessionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Session.StateChanged += (_, state) => changedState.TrySetResult(state);

        // Act
        await client.InitializeAsync(cancellationToken);
        var state = await changedState.Task.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(state.WaitReason).IsEqualTo(WaitReason.DialogOpen);
    }

    [Test]
    public async Task Initialize_NextConnection_ReleasesPreviousObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);
        using var nextClient = AddinClient.Open(connection.Addin.Connect(), NullLogger.Instance);

        // Act
        await nextClient.InitializeAsync(cancellationToken);
        var error = await ContractAssertions.AssertRejectedAsync(() => nextClient.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [document.ObjectId] }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = document.ObjectId });
    }

    [Test]
    public async Task Initialize_OpenDialogDuringRegistration_RaisesNoChange(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(2027, ModelSize.Medium, TimeProvider.System, NullLogger.Instance);
        addin.Revit.IsDialogOpen = true;
        var changedStates = new List<SessionState>();
        addin.Session.StateChanged += (_, state) => changedStates.Add(state);

        // Act
        await addin.Session.InitializeAsync(new InitializeRequest { ProtocolVersion = ProtocolVersion.Current, ProductVersion = "2027.0.0" }, cancellationToken);

        // Assert
        await Assert.That(changedStates).IsEmpty().Because("the registration initializes the session after each change");
    }

    [Test]
    [MethodDataSource(nameof(StateChanges))]
    public async Task StateChanged_SettingChanges_DescribesRevit(Action<EmulatedRevit> change, SessionState expectedState, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var changedState = new TaskCompletionSource<SessionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Session.StateChanged += (_, state) => changedState.TrySetResult(state);

        // Act
        change(connection.Addin.Revit);
        var state = await changedState.Task.WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(state.WaitReason).IsEqualTo(expectedState.WaitReason);
            await Assert.That(state.Theme).IsEqualTo(expectedState.Theme);
            await Assert.That(state.BackgroundColor).IsEqualTo(expectedState.BackgroundColor);
            await Assert.That(state.Documents).IsEquivalentTo(expectedState.Documents);
        }
    }

    [Test]
    public async Task StateChanged_NewProjectActivated_MarksItsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.IsNewProjectOpen = true;
        var states = Channel.CreateUnbounded<SessionState>();
        connection.Client.Session.StateChanged += (_, state) => states.Writer.TryWrite(state);

        // Act
        connection.Addin.Revit.IsNewProjectActive = true;
        var activatedState = await ReadStateAsync(static state => state.Documents.Any(static document => document is { Name: "Project1", IsActive: true }));
        var openedDocument = await connection.OpenAsync("Document", cancellationToken);
        connection.Addin.Revit.IsNewProjectOpen = false;
        var closedState = await ReadStateAsync(static state => state.Documents.Count == 1);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(activatedState.Documents.Where(static document => document.IsActive)).HasSingleItem();
            await Assert.That(openedDocument.Name).IsEqualTo("Project1");
            await Assert.That(closedState.Documents.Single().IsActive).IsTrue();
        }

        async Task<SessionState> ReadStateAsync(Predicate<SessionState> match)
        {
            while (true)
            {
                var state = await states.Reader.ReadAsync(cancellationToken);
                if (match.Invoke(state))
                {
                    return state;
                }
            }
        }
    }

    [Test]
    public async Task IsDocumentOpen_OpenedAgain_HasNextIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);

        // Act
        connection.Addin.Revit.IsDocumentOpen = false;
        connection.Addin.Revit.IsDocumentOpen = true;
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [document.ObjectId] }, cancellationToken));

        // Assert
        await Assert.That(connection.Addin.Revit.Session.Document!.Id).IsEqualTo("d:2");
        await Assert.That(error).IsEqualTo(new DocumentClosedError());
    }

    [Test]
    public async Task WindowRequested_CommandOnRibbon_ContainsOpenObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var windowRequest = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Session.WindowRequested += (_, request) => windowRequest.TrySetResult(request);

        // Act
        await connection.Addin.OpenWindowAsync(connection.Addin.Revit.Session.Document!.Object);
        var request = await windowRequest.Task.WaitAsync(cancellationToken);
        var result = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = request.ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(result.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.Document");
    }

    [Test]
    public async Task IsDialogOpen_PersonOpensObject_WaitsWhileListOfMembersResponds(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);
        connection.Addin.Revit.IsDialogOpen = true;

        // Act
        var openRequest = connection.OpenAsync("Application", cancellationToken);
        var members = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = document.ObjectId, Filter = new MemberFilter() }, cancellationToken);
        var isCompletedBeforeClose = openRequest.IsCompleted;
        connection.Addin.Revit.IsDialogOpen = false;
        var application = await openRequest;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Members).IsNotEmpty();
            await Assert.That(isCompletedBeforeClose).IsFalse();
            await Assert.That(application.Name).IsEqualTo("Application");
        }
    }

    public static IEnumerable<Func<(Action<EmulatedRevit> Change, SessionState ExpectedState)>> StateChanges()
    {
        OpenDocument[] documents = [new() { Id = "d:1", Name = "Snowdon Towers Sample Architectural.rvt", IsActive = true }];

        yield return () => (static revit => revit.IsDialogOpen = true, new SessionState { Documents = documents, WaitReason = WaitReason.DialogOpen, Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" });
        yield return () => (static revit => revit.IsCommandActive = true, new SessionState { Documents = documents, WaitReason = WaitReason.CommandActive, Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" });
        yield return () => (static revit => revit.IsDocumentOpen = false, new SessionState { Documents = [], Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" });
        yield return () => (static revit => revit.IsNewProjectOpen = true, new SessionState { Documents = [..documents, new OpenDocument { Id = "d:2", Name = "Project1", IsActive = false }], Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" });
        yield return () => (static revit => revit.ThemeOption = ThemeOption.Dark, new SessionState { Documents = documents, Theme = RevitTheme.Dark, BackgroundColor = "#000000" });
        yield return () => (static revit => revit.SystemTheme = RevitTheme.Dark, new SessionState { Documents = documents, Theme = RevitTheme.Dark, BackgroundColor = "#000000" });
    }
}
