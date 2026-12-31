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
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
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
        FindSegmented(window, "Unit system").SelectedIndex = 2;
        FindSegmented(window, "Rounding").SelectedIndex = 2;
        window.FindVisible<Slider>().Single().Value = 3;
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
            HasStickyLines = false,
            MaxStickyLineCount = 3,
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
            await Assert.That(groups.Keys).IsEquivalentTo(["Window", "Sticky Lines", "Ribbon", "Values"], CollectionOrdering.Matching);
            await Assert.That(groups["Window"]).IsEquivalentTo(["Background", "Windows accent color", "Always on top", "Remember the window size and position"], CollectionOrdering.Matching);
            await Assert.That(groups["Sticky Lines"]).IsEquivalentTo(["Show sticky lines while scrolling", "Maximum number of lines"], CollectionOrdering.Matching);
            await Assert.That(groups["Ribbon"]).IsEquivalentTo(["Button on the Modify tab"]);
            await Assert.That(groups["Values"]).IsEquivalentTo(["Unit system", "Rounding"], CollectionOrdering.Matching);
            await Assert.That(topmostCard.Description).IsEqualTo("The window remains in front of Revit when you click in Revit");
            await Assert.That(toggles).All(static toggle => AutomationProperties.GetName(toggle) == (string?)toggle.FindAncestorOfType<SettingsCard>()!.Header);
        }
    }

    [Test]
    [Arguments(0, "Example: 0.4101049869")]
    [Arguments(1, "Example: 0.41. A copied value has all digits: 0.4101049869.")]
    [Arguments(3, "Example: 0.410105. A copied value has all digits: 0.4101049869.")]
    public async Task Rounding_Item_ShowsExample(int index, string expectedDescription, CancellationToken cancellationToken)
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
        button.Command!.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(indexesBefore).All(indexes => indexes is (2, 1));
        await Assert.That(desktop.Windows.Select(GetIndexes)).All(indexes => indexes is (0, 0));
        await Assert.That(settings.Current).IsEqualTo(new GeneralSettings());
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
