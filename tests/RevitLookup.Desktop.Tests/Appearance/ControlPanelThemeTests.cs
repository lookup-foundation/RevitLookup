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

using Avalonia;
using Avalonia.Styling;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Appearance;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPanelThemeTests : IDisposable
{
    private readonly ProductFolders _folders;
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));
    private readonly GitHubServer _server = GitHubServer.Start();
    private readonly DesktopSession _session;

    public ControlPanelThemeTests()
    {
        _folders = new ProductFolders { RoamingPath = Path.Combine(_path, "Roaming"), LocalPath = Path.Combine(_path, "Local"), WpfPath = Path.Combine(_path, "Wpf") };
        _session = new DesktopSession("RevitLookup.Desktop", "RevitLookup.Desktop.Tests", new WindowSettings(_folders.RoamingPath), GitHubReleases.Create(_server.Address), TimeProvider.System, NullLoggerFactory.Instance);
    }

    public void Dispose()
    {
        _session.Dispose();
        _server.Dispose();

        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    [Test]
    public async Task Theme_SeveralChanges_ApplyToPanelAndWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act and Assert
        await Assert.That(window.ActualThemeVariant).IsEqualTo(panel.Window.ActualThemeVariant);
        await AssertWindowFollowsPanelAsync(window, panel, cancellationToken);
    }

    [Test]
    public async Task Theme_OtherVersionOfRevit_AppliesToPanelAndNextWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        using (var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders))
        {
            var window = await desktop.RequestWindowAsync(cancellationToken);
            await AssertWindowFollowsPanelAsync(window, panel, cancellationToken);
        }

        panel.ViewModel.Revit.Theme = ThemeOption.Dark;

        // Act
        panel.ViewModel.Revit.Version = 2025;
        using var nextDesktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);
        var nextWindow = await nextDesktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(_session.Addin.Revit.Session.RevitVersion).IsEqualTo(2025);
        await Assert.That(nextWindow.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
        await AssertWindowFollowsPanelAsync(nextWindow, panel, cancellationToken);
    }

    [Test]
    public async Task Theme_FirstWindowOfLaterVersion_IgnoresOwnThemeOfEarlierWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        panel.ViewModel.Revit.Version = 2025;
        using (var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders))
        {
            desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { Theme = WindowTheme.Light, DecimalDigitCount = 3 });
        }

        // Act
        panel.ViewModel.Revit.Version = 2027;
        panel.ViewModel.Revit.Theme = ThemeOption.Dark;
        using var nextDesktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);
        var nextWindow = await nextDesktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(nextWindow.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(nextDesktop.GetService<SettingsFile<GeneralSettings>>().Current).IsEqualTo(new GeneralSettings { DecimalDigitCount = 3 });
    }

    [Test]
    [Arguments(2025)]
    [Arguments(2026)]
    public async Task Theme_FirstWindowOfThirdVersion_CopiesLatestChange(int latestVersion, CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        foreach (var version in (int[])[2025, 2026])
        {
            var path = Path.Combine(ProductFolders.GetSettingsPath(_folders.RoamingPath, $"{version}"), GeneralSettings.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, $$"""{ "theme": "light", "decimalDigitCount": {{version - 2020}} }""");
            File.SetLastWriteTimeUtc(path, new DateTime(2026, 1, version == latestVersion ? 2 : 1, 0, 0, 0, DateTimeKind.Utc));
        }

        panel.ViewModel.Revit.Version = 2027;

        // Act
        panel.ViewModel.Revit.Theme = ThemeOption.Dark;
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current).IsEqualTo(new GeneralSettings { DecimalDigitCount = latestVersion - 2020 });
    }

    [Test]
    public async Task Theme_SystemThemeChanges_AppliesToWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await AssertWindowFollowsPanelAsync(window, panel, cancellationToken);
        panel.ViewModel.Revit.Theme = ThemeOption.System;

        // Act
        panel.ViewModel.Revit.SystemTheme = RevitTheme.Dark;
        await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == ThemeVariant.Dark, cancellationToken);
        panel.ViewModel.Revit.SystemTheme = RevitTheme.Light;
        await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == ThemeVariant.Light, cancellationToken);

        // Assert
        await Assert.That(_session.Addin.Revit.Theme).IsEqualTo(RevitTheme.Light);
    }

    [Test]
    [Arguments(WindowTheme.Dark)]
    [Arguments(WindowTheme.Light)]
    public async Task Theme_WindowWithOwnTheme_ReplacesItWithThemeOfRevit(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        var page = (GeneralPageViewModel)window.FindVisible<GeneralPage>().Single().DataContext!;
        page.ThemeIndex = (int)theme;

        // Act and Assert
        await AssertWindowFollowsPanelAsync(window, panel, cancellationToken);
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current.Theme).IsEqualTo(WindowTheme.System);
    }

    [Test]
    public async Task Theme_VersionWithoutThemes_IsThemeOfSystem(CancellationToken cancellationToken)
    {
        // Arrange
        using var panel = new OpenPanel(_session, _server);
        panel.ViewModel.Revit.Theme = ThemeOption.Dark;

        // Act
        panel.ViewModel.Revit.Version = 2023;
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin, folders: _folders);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(panel.Window.RequestedThemeVariant).IsEqualTo(ThemeVariant.Default);
            await Assert.That(Application.Current!.RequestedThemeVariant).IsEqualTo(ThemeVariant.Default);
            await Assert.That(window.ActualThemeVariant).IsEqualTo(panel.Window.ActualThemeVariant);
        }
    }

    private static async Task AssertWindowFollowsPanelAsync(MainWindow window, OpenPanel panel, CancellationToken cancellationToken)
    {
        ThemeOption[] themes = [ThemeOption.Dark, ThemeOption.Light, ThemeOption.Dark, ThemeOption.Light];
        foreach (var theme in themes)
        {
            panel.ViewModel.Revit.Theme = theme;
            var expectedTheme = theme is ThemeOption.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
            await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == expectedTheme, cancellationToken);

            await Assert.That(panel.Window.ActualThemeVariant).IsEqualTo(expectedTheme);
        }
    }

    /// <summary>
    ///     Represents the control panel on the user interface thread of the test.
    /// </summary>
    private sealed class OpenPanel : IDisposable
    {
        private readonly GitHubSettingsClient _gitHub;

        public OpenPanel(DesktopSession session, GitHubServer server)
        {
            _gitHub = new GitHubSettingsClient(server.Address);
            ViewModel = new ControlPanelViewModel(new CommandsViewModel(session), new DocumentViewModel(session), new RevitViewModel(session), new GitHubViewModel(session, _gitHub));
            Window = new ControlPanelWindow(ViewModel);
            Window.Show();
        }

        public ControlPanelViewModel ViewModel { get; }

        public ControlPanelWindow Window { get; }

        public void Dispose()
        {
            Window.Close();
            ViewModel.Commands.Dispose();
            ViewModel.Document.Dispose();
            ViewModel.Revit.Dispose();
            ViewModel.GitHub.Dispose();
            _gitHub.Dispose();
            ViewModel.Dispose();
        }
    }
}
