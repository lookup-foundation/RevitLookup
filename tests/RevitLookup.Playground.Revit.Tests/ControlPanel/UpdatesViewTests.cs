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

using System.Net;
using System.Net.Sockets;
using System.Text;
using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class UpdatesViewTests : IAsyncDisposable
{
    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    public async Task Versions_UpdateFromReleaseToRestart_ShowEachStep(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("Updates");
        var stateBefore = GetState();

        // Act
        Window.Choose("Latest version", "1.1.0");
        var stateAfterRelease = GetState();
        Window.Choose("Installed version", "1.1.0");
        var stateAfterInstallation = GetState();
        var versionBeforeRestart = await ReadProductVersionAsync();
        Window.ClickButton("Restart Revit");
        var stateAfterRestart = GetState();
        var versionAfterRestart = await ReadProductVersionAsync();
        Window.OpenTab("RevitLookup");
        var title = Window.Header.Title;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stateBefore).IsEqualTo(("RevitLookup is up to date", false, false, false, "1.0.0"));
            await Assert.That(stateAfterRelease).IsEqualTo(("RevitLookup 1.1.0 is available", true, false, false, "1.0.0"));
            await Assert.That(stateAfterInstallation).IsEqualTo(("RevitLookup 1.1.0 is installed", false, true, true, "1.0.0"));
            await Assert.That(versionBeforeRestart).IsEqualTo("1.0.0");
            await Assert.That(stateAfterRestart).IsEqualTo(("RevitLookup is up to date", false, false, false, "1.1.0"));
            await Assert.That(versionAfterRestart).IsEqualTo("1.1.0");
            await Assert.That(title).IsEqualTo("RevitLookup 1.1.0");
        }

        (string? Title, bool IsFirstStepNext, bool IsSecondStepNext, bool CanRestart, string? LoadedVersion) GetState()
        {
            var steps = Window.FindVisible<SymbolIcon>().Where(static icon => icon.Classes.Contains("step")).Select(static icon => icon.Classes.Contains("next")).ToArray();

            return (Window.Header.Title, steps[0], steps[1], Window.FindVisible<Button>().Any(static button => button.Content is "Restart Revit"), Window.FindVisible<TextBlock>().Single(static textBlock => textBlock.Name == "LoadedVersion").Text);
        }

        async Task<string> ReadProductVersionAsync() => (await Session.Addin.Session.InitializeAsync(new InitializeRequest { ProtocolVersion = ProtocolVersion.Current, ProductVersion = ProductVersion.Current }, cancellationToken)).ProductVersion;
    }

    [Test]
    public async Task GitHubSettings_Options_ApplyToServer(CancellationToken cancellationToken)
    {
        // Arrange
        var server = _emulator.GetService<GitHubServer>();
        Window.ShowTab("Updates");

        // Act
        Window.Choose("Latest version", "1.1.0");
        Window.ClickOption("Response delay", "5 s");
        Window.Choose("Response error", "Request limit");
        await Window.WaitAsync(() => server.Settings == new GitHubSettings { HasNewVersion = true, Delay = TimeSpan.FromSeconds(5), Error = ResponseError.RequestLimit }, cancellationToken);
        var messages = Window.FindVisible<InfoBar>().ToArray();
        Window.Close();

        // Assert
        await Assert.That(messages).IsEmpty();
    }

    [Test]
    public async Task Reset_Click_SwitchesOffDelaysAndErrors(CancellationToken cancellationToken)
    {
        // Arrange
        var server = _emulator.GetService<GitHubServer>();
        Window.ShowTab("Updates");
        Window.Choose("Latest version", "1.1.0");
        Window.Choose("Installation type", "All users");
        var marksBefore = GetMarks();

        // Act
        Window.ClickOption("Response delay", "1 s");
        var marksOfDelay = GetMarks();
        Window.Choose("Response error", "No connection");
        Window.ClickOption("Installation time", "5 s");
        Window.Choose("Installation error", "Installer error");
        var marks = GetMarks();
        Window.ClickButton("Reset");
        var marksAfter = GetMarks();
        await Window.WaitAsync(() => server.Settings == new GitHubSettings { HasNewVersion = true }, cancellationToken);
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(marksBefore).IsEqualTo((null, "", ""));
            await Assert.That(marksOfDelay).IsEqualTo(("Switched on: 1 delay", "Updates", "Response delay"));
            await Assert.That(marks).IsEqualTo(("Switched on: 2 delays, 2 errors", "Updates", "Response delay, Response error, Installation time, Installation error"));
            await Assert.That(marksAfter).IsEqualTo(marksBefore);
            await Assert.That((Session.Updates.InstallationTime, Session.Updates.InstallationError)).IsEqualTo((TimeSpan.Zero, InstallationError.None));
            await Assert.That(Session.Updates.InstalledProduct.Kind).IsEqualTo(InstallationKind.MultiUser);
        }

        (string? State, string Tabs, string Cards) GetMarks() => (Window.Header.State, string.Join(", ", Window.MarkedTabs), string.Join(", ", Window.MarkedCards));
    }

    [Test]
    public async Task InstallationSettings_Options_RemainAfterRestart()
    {
        // Arrange
        Window.ShowTab("Updates");

        // Act
        Window.Choose("Installation type", "All users");
        Window.ClickOption("Installation time", "10 s");
        Window.Choose("Installation error", "Unknown publisher");
        Session.Restart();
        var options = (Window.GetOption("Installation type"), Window.GetVisibleOption("Installation time"), Window.GetOption("Installation error"));
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(options).IsEqualTo(("All users", "10 s", "Unknown publisher"));
            await Assert.That(Session.Updates.InstalledProduct.Kind).IsEqualTo(InstallationKind.MultiUser);
            await Assert.That(Session.Updates.InstallationTime).IsEqualTo(TimeSpan.FromSeconds(10));
            await Assert.That(Session.Updates.InstallationError).IsEqualTo(InstallationError.OtherPublisher);
        }
    }

    [Test]
    public async Task Clear_StoredReleases_AreLoadedAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var updates = Session.Updates.Contract;
        Window.ShowTab("Updates");
        while ((await updates.GetStateAsync(cancellationToken)).Stage is not UpdateStage.Latest)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }

        // Act
        Window.ClickOption("Response delay", "10 s");
        await Window.WaitAsync(() => _emulator.GetService<GitHubServer>().Settings.Delay > TimeSpan.Zero, cancellationToken);
        Window.ClickButton("Clear");
        var state = await updates.GetStateAsync(cancellationToken);
        Window.Close();

        // Assert
        await Assert.That(state).IsEqualTo(new UpdateState { Stage = UpdateStage.Checking });
    }

    [Test]
    public async Task GitHubSettings_StoppedServer_ShowsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab("Updates");
        _emulator.GetService<GitHubServer>().Dispose();

        // Act
        Window.Choose("Latest version", "1.1.0");
        await Window.WaitAsync(() => Window.FindVisible<InfoBar>().Any(), cancellationToken);
        var title = Window.FindVisible<InfoBar>().Single().Title;
        Window.Close();

        // Assert
        await Assert.That(title).IsEqualTo("The emulated GitHub doesn't respond");
    }

    [Test]
    public async Task GitHubSettings_NoResponse_IsDisconnected(CancellationToken cancellationToken)
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        using var client = new GitHubSettingsClient(new Uri($"http://{listener.LocalEndpoint}")) { Timeout = TimeSpan.FromMilliseconds(1) };

        // Act
        using var settings = new UpdatesViewModel(Session, client);

        // Assert
        await Window.WaitAsync(() => settings.IsDisconnected, cancellationToken);
    }

    [Test]
    public async Task GitHubSettings_ServerStopsDuringResponse_IsDisconnectedUntilNextResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        using var client = new GitHubSettingsClient(new Uri($"http://{listener.LocalEndpoint}"));
        using var settings = new UpdatesViewModel(Session, client);

        // Act
        await RespondAsync("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 100\r\n\r\n{");
        await Window.WaitAsync(() => settings.IsDisconnected, cancellationToken);
        settings.LatestVersion = settings.Versions[1];
        await RespondAsync("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n");

        // Assert
        await Window.WaitAsync(() => !settings.IsDisconnected, cancellationToken);

        async Task RespondAsync(string response)
        {
            using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
            await using var stream = connection.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes(response), cancellationToken);
            connection.Client.Shutdown(SocketShutdown.Send);

            // The client closes the connection when it receives the end of the response
            await stream.CopyToAsync(Stream.Null, cancellationToken);
        }
    }
}
