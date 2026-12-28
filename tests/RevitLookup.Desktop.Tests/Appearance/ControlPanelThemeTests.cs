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

using Avalonia.Styling;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.ControlPanel;
using RevitLookup.Playground.Desktop;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Appearance;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPanelThemeTests : IDisposable
{
    private readonly RevitViewModel _panel;
    private readonly DesktopSession _session = new("RevitLookup.Desktop", TimeProvider.System, NullLoggerFactory.Instance);

    public ControlPanelThemeTests()
    {
        _panel = new RevitViewModel(_session);
    }

    public void Dispose()
    {
        _panel.Dispose();
        _session.Dispose();
    }

    [Test]
    public async Task Theme_SeveralChanges_ChangeWindowInBothDirections(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act and Assert
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current.Theme).IsEqualTo(WindowTheme.System);
        await AssertWindowFollowsPanelAsync(window, cancellationToken);
    }

    [Test]
    public async Task Theme_OtherVersionOfRevit_ChangesNextWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using (var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin))
        {
            var window = await desktop.RequestWindowAsync(cancellationToken);
            await AssertWindowFollowsPanelAsync(window, cancellationToken);
        }

        _panel.Theme = RevitTheme.Dark;

        // Act
        _panel.Version = 2025;
        using var nextDesktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin);
        var nextWindow = await nextDesktop.RequestWindowAsync(cancellationToken);

        // Assert
        await Assert.That(_session.Addin.Revit.Session.RevitVersion).IsEqualTo(2025);
        await Assert.That(nextWindow.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
        await AssertWindowFollowsPanelAsync(nextWindow, cancellationToken);
    }

    [Test]
    public async Task Theme_WindowWithDarkTheme_IgnoresRevitUntilSettingThatPanelNames(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, addin: _session.Addin);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        var page = (GeneralPageViewModel)window.FindVisible<GeneralPage>().Single().DataContext!;
        page.ThemeIndex = (int)WindowTheme.Dark;
        _panel.Theme = RevitTheme.Dark;

        // Act
        _panel.Theme = RevitTheme.Light;
        await ConnectedDesktop.WaitAsync(() => desktop.GetService<RevitSession>().State.Theme is RevitTheme.Light, cancellationToken);
        ConnectedDesktop.Settle();
        var chosenTheme = window.ActualThemeVariant;
        page.ThemeIndex = (int)WindowTheme.System;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(chosenTheme).IsEqualTo(ThemeVariant.Dark);
            await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Light);
            await Assert.That(_panel.ThemeText).Contains($"\"{page.SystemThemeName}\"");
        }
    }

    private async Task AssertWindowFollowsPanelAsync(MainWindow window, CancellationToken cancellationToken)
    {
        RevitTheme[] themes = [RevitTheme.Dark, RevitTheme.Light, RevitTheme.Dark, RevitTheme.Light];
        foreach (var theme in themes)
        {
            _panel.Theme = theme;
            var expectedTheme = theme is RevitTheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
            await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant == expectedTheme, cancellationToken);

            await Assert.That(window.ActualThemeVariant).IsEqualTo(expectedTheme);
        }
    }
}
