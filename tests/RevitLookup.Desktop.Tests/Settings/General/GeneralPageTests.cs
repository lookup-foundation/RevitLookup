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

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings.General;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class GeneralPageTests
{
    [Test]
    public async Task Controls_Change_WritesSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Act
        window.FindVisible<ListBox>().Single(list => list.Classes.Contains("tiles")).SelectedIndex = 2;
        FindSegmented(window, "Background").SelectedIndex = 3;
        FindSegmented(window, "Accent color").SelectedIndex = 0;
        FindSegmented(window, "Unit system").SelectedIndex = 2;
        FindSegmented(window, "Rounding").SelectedIndex = 2;
        foreach (var toggle in window.FindVisible<ToggleSwitch>())
        {
            toggle.IsChecked = !toggle.IsChecked;
        }

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current).IsEqualTo(new GeneralSettings
        {
            Theme = WindowTheme.Dark,
            Background = WindowBackground.Mica,
            HasWindowsAccentColor = false,
            IsAboveRevit = false,
            IsWindowSizeRemembered = true,
            HasModifyTabButton = true,
            UnitSystem = UnitSystem.Imperial,
            DecimalDigitCount = 3
        });
    }

    [Test]
    public async Task Groups_EachSetting_IsInGroupOfItsSubject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(Section.Settings);

        // Assert
        var groups = window.FindVisible<SettingsGroup>().ToDictionary(static group => (string)group.Header!, static group => group.FindVisible<SettingsCard>().Select(static card => (string)card.Header!).ToArray());
        var toggles = window.FindVisible<ToggleSwitch>();
        var topmostCard = window.FindVisible<SettingsCard>().Single(static card => card.Header is "Always on top");

        using (Assert.Multiple())
        {
            await Assert.That(groups.Keys).IsEquivalentTo(["Theme", "Window", "Ribbon", "Values"], CollectionOrdering.Matching);
            await Assert.That(groups["Window"]).IsEquivalentTo(["Background", "Accent color", "Always on top", "Remember the window size and position"], CollectionOrdering.Matching);
            await Assert.That(groups["Ribbon"]).IsEquivalentTo(["Button on the Modify tab"]);
            await Assert.That(groups["Values"]).IsEquivalentTo(["Unit system", "Rounding"], CollectionOrdering.Matching);
            await Assert.That(topmostCard.Description).IsEqualTo("Stays above the Revit window");
            await Assert.That(toggles).All(static toggle => AutomationProperties.GetName(toggle) == (string?)toggle.FindAncestorOfType<SettingsCard>()!.Header);
        }
    }

    [Test]
    [Arguments(PhysicalKey.ArrowRight, WindowTheme.Dark)]
    [Arguments(PhysicalKey.ArrowDown, WindowTheme.Dark)]
    [Arguments(PhysicalKey.ArrowLeft, WindowTheme.System)]
    [Arguments(PhysicalKey.ArrowUp, WindowTheme.System)]
    [Arguments(PhysicalKey.Home, WindowTheme.System)]
    [Arguments(PhysicalKey.End, WindowTheme.Dark)]
    public async Task ThemeTiles_Key_SelectsOtherTile(PhysicalKey key, WindowTheme expectedTheme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        window.Click(FindThemeTile(window, WindowTheme.Light));

        // Act
        window.Press(key);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current.Theme).IsEqualTo(expectedTheme);
        await Assert.That(FindThemeTile(window, expectedTheme).IsSelected).IsTrue();
    }

    [Test]
    public async Task ThemeTiles_ClickWithControlOnSelectedTile_PreservesSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        window.Click(FindThemeTile(window, WindowTheme.Dark));

        // Act
        window.Click(FindThemeTile(window, WindowTheme.Dark), RawInputModifiers.Control);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<GeneralSettings>>().Current.Theme).IsEqualTo(WindowTheme.Dark);
        await Assert.That(FindThemeTile(window, WindowTheme.Dark).IsSelected).IsTrue();
    }

    [Test]
    [MatrixDataSource]
    public async Task ThemeTiles_ThemeChangesWhilePageIsHidden_SelectTileOfTheme([Matrix(true, false)] bool isOtherPage, [Matrix(WindowTheme.System, WindowTheme.Light)] WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        window.OpenPage("General");
        window.Click(FindThemeTile(window, WindowTheme.Dark));
        if (isOtherPage)
        {
            window.OpenPage("Command Line");
        }
        else
        {
            window.Open(Section.About);
        }

        // Act
        settings.Update(current => current with { Theme = theme });
        ConnectedDesktop.Settle();
        window.OpenPage("General");
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(settings.Current.Theme).IsEqualTo(theme);
        await Assert.That(window.FindVisible<ListBox>().Single(static list => list.Classes.Contains("tiles")).FindVisible<ListBoxItem>().Select(static tile => tile.IsSelected)).IsEquivalentTo(Enum.GetValues<WindowTheme>().Take(3).Select(value => value == theme), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(800)]
    [Arguments(1400)]
    public async Task ThemeTiles_WidthOfWindow_ShowWholePicturesAndNamesOnOneLine(int width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Act
        window.Resize(width, height: 860);

        // Assert
        var tiles = new[] { WindowTheme.System, WindowTheme.Light, WindowTheme.Dark }.Select(theme => FindThemeTile(window, theme)).ToArray();
        var widths = tiles.Select(static tile => tile.Bounds.Width).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(widths.Max() - widths.Min()).IsLessThanOrEqualTo(1).Because("one tile can have the rest of the division");
            await Assert.That(tiles).All(tile => window.GetPlace(tile).Contains(window.GetPlace(tile.FindVisible<Viewbox>().Single())));
            await Assert.That(tiles.Select(tile => window.GetPlace(tile.FindVisible<TextBlock>().Single()).Y).Distinct()).HasSingleItem().Because("the names are on one line");
        }
    }

    [Test]
    [Arguments(0, "Full precision, for example 0.4101049869")]
    [Arguments(1, "Digits after the decimal point, for example 0.41")]
    [Arguments(3, "Digits after the decimal point, for example 0.410105")]
    public async Task Rounding_Item_ShowsEffectWithExample(int index, string expectedDescription, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);

        // Act
        FindSegmented(window, "Rounding").SelectedIndex = index;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.FindVisible<SettingsCard>().Single(static card => card.Header is "Rounding").Description).IsEqualTo(expectedDescription);
    }

    [Test]
    public async Task RestoreDefaults_ChangedSettings_UpdatesEachWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        settings.Update(current => current with { Theme = WindowTheme.Dark, Background = WindowBackground.Blur });
        var indexesBefore = desktop.Windows.Select(GetIndexes).ToArray();

        // Act
        var button = window.FindVisible<Button>().Single(button => button.Content is "Restore Defaults");
        var isEnabledBefore = button.IsEffectivelyEnabled;
        button.Command!.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(isEnabledBefore).IsTrue();
        await Assert.That(button.IsEffectivelyEnabled).IsFalse();
        await Assert.That(indexesBefore).All(indexes => indexes is (2, 1));
        await Assert.That(desktop.Windows.Select(GetIndexes)).All(indexes => indexes is (0, 0));
        await Assert.That(settings.Current).IsEqualTo(new GeneralSettings());
    }

    private static ListBoxItem FindThemeTile(MainWindow window, WindowTheme theme)
    {
        return window.FindVisible<ListBox>().Single(static list => list.Classes.Contains("tiles")).FindVisible<ListBoxItem>().ElementAt((int)theme);
    }

    private static Segmented FindSegmented(MainWindow window, string name)
    {
        return window.FindVisible<Segmented>().Single(segmented => AutomationProperties.GetName(segmented) == name);
    }

    private static (int ThemeIndex, int BackgroundIndex) GetIndexes(MainWindow window)
    {
        return (window.FindVisible<ListBox>().Single(list => list.Classes.Contains("tiles")).SelectedIndex, FindSegmented(window, "Background").SelectedIndex);
    }
}
