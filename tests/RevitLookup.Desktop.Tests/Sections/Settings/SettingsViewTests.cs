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
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Navigation;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Sections.Settings;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections.Settings;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SettingsViewTests
{
    private static readonly string[] PageNames = ["General", "Geometry", "MCP Server", "Command Line", "Shortcuts"];
    private static readonly string[] ShapePageNames = ["Bounding box", "Face", "Mesh", "Solid", "Curve", "Curve loop", "Point"];

    [Test]
    public async Task SelectedPage_TileAndPath_OpenPages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Geometry");
        var settings = (SettingsViewModel)window.ViewModel.GetSection(window.ViewModel.Section);

        // Act
        window.Click(FindPage(window).FindVisible<Button>().Single(static button => AutomationProperties.GetName(button) is "Solid"));
        var (pageAfterTile, pathAfterTile) = (settings.SelectedPage.Name, settings.Path.Select(static page => page.Name).ToArray());
        window.Click(window.FindVisible<BreadcrumbBarItem>().First());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pageAfterTile).IsEqualTo("Solid");
            await Assert.That(pathAfterTile).IsEquivalentTo(["Geometry", "Solid"], CollectionOrdering.Matching);
            await Assert.That(settings.SelectedPage.Name).IsEqualTo("Geometry");
            await Assert.That(settings.Path.Count).IsEqualTo(1);
            await Assert.That(window.FindPageItem("Solid")).IsNotNull();
        }
    }

    [Test]
    public async Task SelectedPage_CollapsedParent_OpensParent(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Solid");
        var settings = (SettingsViewModel)window.ViewModel.GetSection(window.ViewModel.Section);

        // Act
        window.FindPageItem("Geometry")!.FindAncestorOfType<TreeViewItem>()!.IsExpanded = false;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(settings.SelectedPage.Name).IsEqualTo("Geometry");
        await Assert.That(window.FindPageItem("Solid")).IsNull();
    }

    [Test]
    public async Task SelectedPage_ControlClick_PreservesPage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Geometry");

        // Act
        window.Click(window.FindPageItem("Geometry")!, RawInputModifiers.Control);

        // Assert
        await Assert.That(((SettingsPageViewModel)FindPage(window).DataContext!).Name).IsEqualTo("Geometry");
    }

    [Test]
    public async Task SelectedPage_EachPage_WritesNoSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        foreach (var name in PageNames.Concat(ShapePageNames))
        {
            window.OpenPage(name);
        }

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<GeometrySettings>>().Current).IsEqualTo(new GeometrySettings());
        await Assert.That(File.Exists(Path.Combine(desktop.Folders.RoamingDataPath, "2027", "Settings", "Geometry.json"))).IsFalse();
    }

    [Test]
    public async Task RestoreDefaults_PageGeneral_PreservesOtherSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var generalSettings = desktop.GetService<SettingsFile<GeneralSettings>>();
        var detailsSettings = desktop.GetService<SettingsFile<DetailsSettings>>();
        generalSettings.Update(static settings => settings with { Theme = WindowTheme.Dark, HasModifyTabButton = true, DecimalDigitCount = 2 });
        detailsSettings.Update(static settings => settings with { IsVisible = false });
        window.OpenPage("General");

        // Act
        window.FindVisible<Button>().Single(static button => button.Content is "Restore Defaults").Command!.Execute(null);

        // Assert
        await Assert.That(generalSettings.Current).IsEqualTo(new GeneralSettings());
        await Assert.That(detailsSettings.Current.IsVisible).IsFalse();
    }

    [Test]
    [Arguments(0, false, true)]
    [Arguments(1, true, false)]
    public async Task RestoreDefaults_TwoChangedPages_ChangesOnlySelectedPage(int pageIndex, bool isGeneralChanged, bool isOtherChanged, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        settings.Update(static current => current with { DecimalDigitCount = 2 });
        window.OpenPage("General");
        var generalPage = ((SettingsViewModel)window.ViewModel.GetSection(window.ViewModel.Section)).SelectedPage;
        var otherPage = new ChangedPage();
        var view = window.FindVisible<SettingsView>().Single();
        view.DataContext = new SettingsViewModel([generalPage, otherPage]) { SelectedPage = pageIndex is 0 ? generalPage : otherPage };
        ConnectedDesktop.Settle();

        // Act
        view.FindVisible<Button>().Single(static button => button.Content is "Restore Defaults").Command!.Execute(null);

        // Assert
        await Assert.That(settings.Current != new GeneralSettings()).IsEqualTo(isGeneralChanged);
        await Assert.That(otherPage.IsChanged).IsEqualTo(isOtherChanged);
    }

    [Test]
    [Arguments("General")]
    [Arguments("Geometry")]
    [Arguments("Face")]
    [Arguments("Point")]
    [Arguments("MCP Server")]
    [Arguments("Command Line")]
    [Arguments("Shortcuts")]
    public async Task Tab_Page_FocusesEachControlWithName(string name, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage(name);
        var page = FindPage(window);
        var expectedControls = page.GetVisualDescendants().OfType<Control>().Where(static control => control is { IsEffectivelyVisible: true } and (ToggleSwitch or Button { IsTabStop: true } or CheckBox or Slider or ColorPicker or ListBox or Segmented or SelectableTextBlock) and not SettingsCard && control.TemplatedParent is null).ToArray();

        // Act
        var focusedControls = new List<Control>();
        for (var press = 0; press < 40; press++)
        {
            window.Press(PhysicalKey.Tab);
            focusedControls.Add((Control)window.FocusManager.GetFocusedElement()!);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(expectedControls.Where(control => !focusedControls.Any(focusedControl => focusedControl == control || control.IsVisualAncestorOf(focusedControl)))).IsEmpty();
            await Assert.That(focusedControls.Where(page.IsVisualAncestorOf).Where(static control => string.IsNullOrEmpty(ControlAutomationPeer.CreatePeerForElement(control).GetName()))).IsEmpty();
        }
    }

    private static UserControl FindPage(MainWindow window)
    {
        return window.FindVisible<SettingsView>().Single().FindVisible<UserControl>().First(static control => control.DataContext is SettingsPageViewModel);
    }

    private sealed class ChangedPage : SettingsPageViewModel
    {
        public override string Name => "Changed";

        public override Symbol Icon => Symbol.Settings;

        public bool IsChanged { get; private set; } = true;

        public override IRelayCommand RestoreDefaultsCommand => new RelayCommand(() => IsChanged = false);
    }
}
