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

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Appearance;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ApplicationAppearanceTests
{
    [Test]
    public async Task Attach_ThemeOfRevitChanges_ChangesOpenWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = ThemeOption.Light);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var lightTheme = window.ActualThemeVariant;
        var lightColor = GetBackground(window);

        // Act
        desktop.Addin.Revit.ThemeOption = ThemeOption.Dark;
        await ConnectedDesktop.WaitAsync(() => window.ActualThemeVariant != lightTheme, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(lightTheme).IsEqualTo(ThemeVariant.Light);
            await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Dark);
            await Assert.That(lightColor.ToHsl().L).IsGreaterThan(0.8);
            await Assert.That(GetBackground(window).ToHsl().L).IsLessThan(0.2);
        }
    }

    [Test]
    public async Task Attach_ThemeOfSettings_ReplacesThemeOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.ThemeOption = ThemeOption.Light);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();

        // Act
        settings.Update(current => current with { Theme = WindowTheme.Dark });
        var chosenTheme = window.ActualThemeVariant;
        settings.Update(current => current with { Theme = WindowTheme.System });

        // Assert
        await Assert.That(chosenTheme).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(window.ActualThemeVariant).IsEqualTo(ThemeVariant.Light);
    }

    [Test]
    [Arguments(2023, "Sync with OS")]
    [Arguments(2024, "Sync with Revit")]
    public async Task Attach_VersionOfRevit_SelectsSourceOfTheme(int revitVersion, string expectedName, CancellationToken cancellationToken)
    {
        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion, desktop => desktop.Addin.Revit.ThemeOption = ThemeOption.Dark);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Assert
        var isWindowsTheme = Avalonia.Application.Current!.RequestedThemeVariant == ThemeVariant.Default;
        var page = window.FindVisible<GeneralPage>().Single().DataContext as GeneralPageViewModel;

        await Assert.That(isWindowsTheme).IsEqualTo(revitVersion < 2024);
        await Assert.That(page!.SystemThemeName).IsEqualTo(expectedName);
    }

    [Test]
    public async Task Attach_AccentColorOfSettings_ReplacesAccentColorOfWindows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        var resources = Avalonia.Application.Current!.Resources;

        // Act
        settings.Update(current => current with { HasWindowsAccentColor = false });
        var productColors = GetAccentColors(resources);
        settings.Update(current => current with { HasWindowsAccentColor = true });

        // Assert
        await Assert.That(productColors).IsEquivalentTo(AccentColors.Default.Select(shade => shade.Color));
        await Assert.That(GetAccentColors(resources)).IsEmpty();
    }

    private static Color GetBackground(MainWindow window)
    {
        return ((ISolidColorBrush)window.Background!).Color;
    }

    private static IReadOnlyList<Color> GetAccentColors(IResourceDictionary resources)
    {
        return AccentColors.Default
            .Where(shade => resources.ContainsKey(shade.Key))
            .Select(shade => (Color)resources[shade.Key]!)
            .ToArray();
    }
}
