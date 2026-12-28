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
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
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
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.Theme = RevitTheme.Light);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var lightTheme = window.ActualThemeVariant;
        var lightColor = GetBackground(window);

        // Act
        desktop.Addin.Revit.Theme = RevitTheme.Dark;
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
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Addin.Revit.Theme = RevitTheme.Light);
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
    [Arguments(2023, "Same as Windows")]
    [Arguments(2024, "Same as Revit")]
    public async Task Attach_VersionOfRevit_SelectsSourceOfTheme(int revitVersion, string expectedName, CancellationToken cancellationToken)
    {
        // Act
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion, desktop => desktop.Addin.Revit.Theme = RevitTheme.Dark);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Assert
        var isWindowsTheme = Application.Current!.RequestedThemeVariant == ThemeVariant.Default;
        var page = window.FindVisible<GeneralPage>().Single().DataContext as GeneralPageViewModel;

        await Assert.That(isWindowsTheme).IsEqualTo(revitVersion < 2024);
        await Assert.That(page!.SystemThemeName).IsEqualTo(expectedName);
    }

    [Test]
    public async Task Attach_AccentColorOfSettings_ChangesResources(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        var application = Application.Current!;
        var windowsAccent = application.PlatformSettings!.GetColorValues().AccentColor1;
        var windowsShades = GetShades(application);

        // Act
        settings.Update(current => current with { HasWindowsAccentColor = false });

        // Assert
        await Assert.That(windowsShades).IsEquivalentTo(AccentColors.CreateShades(windowsAccent).Select(shade => shade.Color));
        await Assert.That(GetShades(application)).IsEquivalentTo(AccentColors.Default.Select(shade => shade.Color));
        await Assert.That(GetShades(application)).IsNotEquivalentTo(windowsShades);
    }

    private static Color GetBackground(MainWindow window)
    {
        return ((ISolidColorBrush)window.Background!).Color;
    }

    private static IReadOnlyList<Color> GetShades(Application application)
    {
        return AccentColors.Default.Select(shade => (Color)application.FindResource(shade.Key)!).ToArray();
    }
}
