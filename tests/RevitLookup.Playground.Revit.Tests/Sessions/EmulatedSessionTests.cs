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

using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Assertions.Enums;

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
        using var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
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
        using var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        addin.Revit.ThemeOption = theme;
        using var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);

        // Act
        var result = await client.InitializeAsync(cancellationToken);

        // Assert
        await Assert.That(result.BackgroundColor).IsEqualTo(expectedColor);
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
            await Assert.That(state.Theme).IsEqualTo(expectedState.Theme);
            await Assert.That(state.BackgroundColor).IsEqualTo(expectedState.BackgroundColor);
            await Assert.That(state.Documents).IsEquivalentTo(expectedState.Documents);
        }
    }

    [Test]
    [Arguments(true, WaitReason.DialogOpen)]
    [Arguments(false, WaitReason.CommandActive)]
    public async Task StateChanged_BlockedRevit_NamesReasonForWaitingRequest(bool isDialogOpen, WaitReason expectedReason, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var reasons = new List<WaitReason?>();
        connection.Addin.Session.StateChanged += (_, state) => reasons.Add(state.WaitReason);

        // Act
        (connection.Addin.Revit.IsDialogOpen, connection.Addin.Revit.IsCommandActive) = (isDialogOpen, !isDialogOpen);
        connection.TimeProvider.Advance(RevitQueue.WaitNoticeTime);
        var changeCountWithoutRequest = reasons.Count;
        var request = connection.OpenAsync("Application", cancellationToken);
        await connection.WaitForRequestAsync(cancellationToken);
        connection.TimeProvider.Advance(RevitQueue.WaitNoticeTime);
        (connection.Addin.Revit.IsDialogOpen, connection.Addin.Revit.IsCommandActive) = (false, false);
        await request;

        // Assert
        await Assert.That(changeCountWithoutRequest).IsEqualTo(0);
        await Assert.That(reasons).IsEquivalentTo([expectedReason, (WaitReason?)null], CollectionOrdering.Matching);
    }

    [Test]
    public async Task StateChanged_DocumentActivatedAndClosed_MarksActiveDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var project = connection.Addin.Revit.OpenDocument(ModelSize.Empty);
        connection.Addin.Revit.ActivateDocument(connection.Addin.Revit.Session.Documents[0]);
        var states = Channel.CreateUnbounded<SessionState>();
        connection.Client.Session.StateChanged += (_, state) => states.Writer.TryWrite(state);

        // Act
        connection.Addin.Revit.ActivateDocument(project);
        var activatedState = await ReadStateAsync(static state => state.Documents.Any(static document => document is { Name: "Project1", IsActive: true }));
        var openedDocument = await connection.OpenAsync("Document", cancellationToken);
        connection.Addin.Revit.CloseDocument(project);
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
    public async Task OpenDocument_AfterClose_HasNextIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);

        // Act
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);
        connection.Addin.Revit.OpenDocument(ModelSize.Medium);
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [document.ObjectId] }, cancellationToken));

        // Assert
        await Assert.That(connection.Addin.Revit.Session.ActiveDocument!.Id).IsEqualTo("d:2");
        await Assert.That(error).IsEqualTo(new DocumentClosedError());
    }

    [Test]
    public async Task CloseDocument_LargeProject_FreesItsMemory(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var walls = connection.Addin.Revit.Session.ActiveDocument!.Walls;

        // Act
        var project = await UseLargeProjectAsync(connection, cancellationToken);

        // The add-in references the document of the last quantity and of the last selection until the next ones
        var wall = await connection.OpenAsync($"{walls[0].Id}", cancellationToken);
        await connection.ReadAsync(wall.ObjectId, cancellationToken, "Orientation");
        connection.Addin.Selection.Select([walls[1]]);
        await Task.Yield();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Assert
        await Assert.That(project.IsAlive).IsFalse();
        await Assert.That(connection.Addin.Revit.Session.Documents).Count().IsEqualTo(1);
    }

    [Test]
    public async Task WindowRequested_CommandOnRibbon_ContainsOpenObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var windowRequest = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Session.WindowRequested += (_, request) => windowRequest.TrySetResult(request);

        // Act
        await connection.Addin.OpenWindowAsync(connection.Addin.Revit.Session.ActiveDocument!.Object);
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

    // A variable of the test would reference the document until its end
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> UseLargeProjectAsync(EmulatedConnection connection, CancellationToken cancellationToken)
    {
        var document = connection.Addin.Revit.OpenDocument(ModelSize.Large);
        var groups = await connection.GetGroupsAsync(cancellationToken, documentIndex: 1);
        await connection.GetChildrenAsync(groups.Single(static row => row.Name == "Levels"), cancellationToken);
        var wall = await connection.OpenAsync($"{document.Walls[0].Id}", cancellationToken);
        await connection.ReadAsync(wall.ObjectId, cancellationToken);
        connection.Addin.Selection.Select([document.Walls[0]]);
        ModelCommands.RenumberDoors(connection.Addin.Revit);
        connection.Addin.Revit.CloseDocument(document);

        return new WeakReference(document);
    }

    public static IEnumerable<Func<(Action<EmulatedRevit> Change, SessionState ExpectedState)>> StateChanges()
    {
        OpenDocument[] documents = [new() { Id = "d:1", Name = "Snowdon Towers Sample Architectural.rvt", IsActive = true }];

        yield return () => (static revit => revit.CloseDocument(revit.Session.ActiveDocument!), new SessionState { Documents = [], Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" });
        yield return () => (static revit => revit.OpenDocument(ModelSize.Empty), new SessionState { Documents = [documents[0] with { IsActive = false }, new OpenDocument { Id = "d:2", Name = "Project1", IsActive = true }], Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" });
        yield return () => (static revit => revit.ThemeOption = ThemeOption.Dark, new SessionState { Documents = documents, Theme = RevitTheme.Dark, BackgroundColor = "#000000" });
        yield return () => (static revit => revit.SystemTheme = RevitTheme.Dark, new SessionState { Documents = documents, Theme = RevitTheme.Dark, BackgroundColor = "#000000" });
    }
}
