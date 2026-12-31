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

using System.Diagnostics;
using System.Text.Json.Nodes;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Desktop;

internal sealed class DesktopSessionTests
{
    [Test]
    public async Task OpenWindow_FirstCommand_ConnectsWindowProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = new TestEmulator();
        var session = emulator.Session;
        var windowRequest = ObserveWindowRequest(session);

        // Act
        await session.Addin.OpenWindowAsync(session.Addin.Revit.Session.ActiveDocument!.Object);
        var request = await windowRequest;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(session.IsWindowOpen).IsTrue();
            await Assert.That(session.ProcessId).IsNotNull();
            await Assert.That(request.ObjectIds.Count).IsEqualTo(1);
        }
    }

    [Test]
    public async Task CrashWindow_NextCommand_StartsOtherProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = new TestEmulator();
        var session = emulator.Session;
        await session.Addin.OpenWindowAsync();
        var firstProcessId = session.ProcessId!.Value;
        using var firstProcess = Process.GetProcessById(firstProcessId);

        // Act
        await session.CrashWindowAsync(cancellationToken);
        await firstProcess.WaitForExitAsync(cancellationToken);
        await session.Addin.OpenWindowAsync();

        // Assert
        await Assert.That(session.IsWindowOpen).IsTrue();
        await Assert.That(session.ProcessId).IsNotEqualTo(firstProcessId);
    }

    [Test]
    public async Task Restart_OtherVersion_EndsWindowAndPreservesSettings(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = new TestEmulator();
        var session = emulator.Session;
        var memberDelay = new MemberDelay { Minimum = TimeSpan.FromMilliseconds(10), Maximum = TimeSpan.FromMilliseconds(100) };
        session.Addin.Revit.Delay = TimeSpan.FromMilliseconds(1);
        session.Addin.Revit.Session.MemberDelay = memberDelay;
        session.Addin.Revit.ThemeOption = ThemeOption.Light;
        session.Addin.Revit.SystemTheme = RevitTheme.Dark;
        session.Addin.Revit.Session.ShouldRejectTransactions = true;
        session.Addin.Revit.Session.ShouldFailReading = true;
        session.Addin.Revit.Session.ShouldCancelSaves = true;
        session.Addin.Revit.Session.ShouldFailExports = true;
        session.Addin.Revit.ShouldFailDrawing = true;
        await session.Addin.OpenWindowAsync();
        using var process = Process.GetProcessById(session.ProcessId!.Value);

        // Act
        session.Restart(2023);
        await process.WaitForExitAsync(cancellationToken);
        await session.Addin.OpenWindowAsync();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(session.IsWindowOpen).IsTrue();
            await Assert.That(session.Addin.Revit.Session.RevitVersion).IsEqualTo(2023);
            await Assert.That(session.Addin.Revit.Delay).IsEqualTo(TimeSpan.FromMilliseconds(1));
            await Assert.That(session.Addin.Revit.Session.MemberDelay).IsEqualTo(memberDelay);
            await Assert.That(session.Addin.Revit.ThemeOption).IsEqualTo(ThemeOption.Light);
            await Assert.That(session.Addin.Revit.SystemTheme).IsEqualTo(RevitTheme.Dark);
            await Assert.That(session.Addin.Revit.Session.ShouldRejectTransactions).IsTrue();
            await Assert.That(session.Addin.Revit.Session.ShouldFailReading).IsTrue();
            await Assert.That(session.Addin.Revit.Session.ShouldCancelSaves).IsTrue();
            await Assert.That(session.Addin.Revit.Session.ShouldFailExports).IsTrue();
            await Assert.That(session.Addin.Revit.ShouldFailDrawing).IsTrue();
        }
    }

    [Test]
    public async Task Restart_OtherVersion_OpensSameProjects(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = new TestEmulator();
        var session = emulator.Session;
        var closedProject = session.Addin.Revit.OpenDocument(ModelSize.Empty);
        session.Addin.Revit.OpenDocument(ModelSize.Empty);
        session.Addin.Revit.OpenDocument(ModelSize.Large);
        session.Addin.Revit.CloseDocument(closedProject);
        session.Addin.Revit.ActivateDocument(session.Addin.Revit.Session.Documents[1]);
        session.Addin.Revit.ChangeUnits(ProjectUnits.Imperial);

        // Act
        session.Restart(2023);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(session.Addin.Revit.Session.Documents.Select(static document => (document.Name, document.Project.Size, document.Units))).IsEquivalentTo(
            [
                ("Snowdon Towers Sample Architectural.rvt", ModelSize.Medium, ProjectUnits.Metric),
                ("Project2", ModelSize.Empty, ProjectUnits.Imperial),
                ("Riverside Office Tower.rvt", ModelSize.Large, ProjectUnits.Metric)
            ], CollectionOrdering.Matching);
            await Assert.That(session.Addin.Revit.Session.ActiveDocument?.Name).IsEqualTo("Project2");
            await Assert.That(session.Addin.Revit.CanUndo).IsFalse().Because("a restart of Revit clears the list of changes");
        }
    }

    [Test]
    public async Task OpenWindow_SavedDarkTheme_FollowsRevitAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = new TestEmulator();
        var path = WriteSettings(emulator, """{ "theme": "dark", "isAboveRevit": false }""");

        // Act
        await emulator.Session.Addin.OpenWindowAsync();
        var fields = JsonNode.Parse(await File.ReadAllTextAsync(path, cancellationToken))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((string?)fields["theme"]).IsEqualTo("system");
            await Assert.That((bool?)fields["isAboveRevit"]).IsFalse();
        }
    }

    [Test]
    public async Task OpenWindow_ProductFolder_ContainsLogOfProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = new TestEmulator();
        WriteSettings(emulator, "{ damaged");
        var logsPath = Path.Combine(emulator.ProductFolder.LocalDataPath, "Logs");

        // Act
        await emulator.Session.Addin.OpenWindowAsync();
        while (!Directory.Exists(logsPath) || Directory.GetFiles(logsPath) is [])
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }

        // Assert
        await Assert.That(Path.GetFileName(Directory.GetFiles(logsPath).Single())).Contains($"-{emulator.Session.ProcessId}.");
    }

    [Test]
    public async Task ChangeTheme_WindowWithoutSettings_CreatesNoFile()
    {
        // Arrange
        await using var emulator = new TestEmulator();

        // Act
        emulator.Session.ChangeTheme(ThemeOption.Dark);

        // Assert
        await Assert.That(emulator.Session.Addin.Revit.Theme).IsEqualTo(RevitTheme.Dark);
        await Assert.That(Directory.Exists(emulator.ProductFolder.RoamingDataPath)).IsFalse();
    }

    private static string WriteSettings(TestEmulator emulator, string text)
    {
        var directory = Directory.CreateDirectory(Path.Combine(emulator.ProductFolder.RoamingDataPath, "2027", "Settings"));
        var path = Path.Combine(directory.FullName, "General.json");
        File.WriteAllText(path, text);

        return path;
    }

    private static Task<WindowRequest> ObserveWindowRequest(DesktopSession session)
    {
        var windowRequest = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Addin.WindowConnected += (_, contracts) => contracts.Session.WindowRequested += (_, request) => windowRequest.TrySetResult(request);

        return windowRequest.Task;
    }
}
