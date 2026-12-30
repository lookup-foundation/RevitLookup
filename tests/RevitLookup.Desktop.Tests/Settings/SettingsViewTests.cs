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
using LookupFoundation.UI.Avalonia.Inspection;
using LookupFoundation.UI.Avalonia.Navigation;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SettingsViewTests
{
    private static readonly string[] PageNames = ["General", "Geometry", "MCP Server", "Command Line", "Shortcuts"];
    private static readonly string[] ShapePageNames = ["Bounding box", "Face", "Mesh", "Solid", "Curve", "Curve loop", "Point"];

    /// <summary>
    ///     The largest difference of the width of four tiles that have whole pixels.
    /// </summary>
    private const double TileRounding = 4 * 0.5;

    /// <summary>
    ///     The longest description of a setting.
    /// </summary>
    /// <remarks>The value is the limit of the <see href="https://plugins.jetbrains.com/docs/intellij/inline-help-text.html">inline help</see> of JetBrains.</remarks>
    private const int MaxDescriptionLength = 70;

    [Test]
    public async Task Pages_Section_HaveOrderOfDesign(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.OpenPage("General");

        // Assert
        var pages = ((SettingsViewModel)window.ViewModel.GetSection(window.ViewModel.Section)).Pages;

        await Assert.That(pages.Select(static page => page.Name)).IsEquivalentTo(PageNames, CollectionOrdering.Matching);
        await Assert.That(pages.Where(static page => page.HasDefaults).Select(static page => page.Name)).IsEquivalentTo(["General", "Geometry"]);
        await Assert.That(pages.SelectMany(static page => page.Children).Select(static page => page.Name)).IsEquivalentTo(ShapePageNames, CollectionOrdering.Matching);
        await Assert.That(window.FindPageItem("Solid")).IsNull().Because("the list shows the kinds after the page Geometry opens");
    }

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
        await Assert.That(File.Exists(Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "Geometry.json"))).IsFalse();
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
    [Arguments(800)]
    [Arguments(900)]
    [Arguments(1200)]
    [Arguments(1900)]
    public async Task Page_Width_IsInCenterWithMargins(int width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width, height: 800);

        using (Assert.Multiple())
        {
            foreach (var name in PageNames.Concat(ShapePageNames))
            {
                // Act
                window.OpenPage(name);

                // Assert
                var page = FindPage(window);
                var (pagePlace, islandPlace) = (window.GetPlace(page), window.GetPlace(page.FindAncestorOfType<ScrollViewer>()!));

                await Assert.That(pagePlace.Center.X).IsEqualTo(islandPlace.Center.X).Within(1).Because(name);
                await Assert.That(pagePlace.Left - islandPlace.Left).IsGreaterThanOrEqualTo(12).Because(name);
                await Assert.That(pagePlace.Width).IsLessThanOrEqualTo(708).Because(name);
                await Assert.That(page.GetVisualDescendants().OfType<Control>().Where(static control => control.IsEffectivelyVisible && control.FindAncestorOfType<Viewbox>() is null).Select(window.GetPlace)).All(place => place.Right <= pagePlace.Right + TileRounding).Because(name);
            }
        }
    }

    [Test]
    [Arguments(800)]
    [Arguments(1400)]
    public async Task Page_Cards_HavePictureAndNameInOneColumn(int width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width, height: 3000);

        using (Assert.Multiple())
        {
            foreach (var name in PageNames.Concat(ShapePageNames))
            {
                // Act
                window.OpenPage(name);

                // Assert
                var cards = FindPage(window).FindVisible<SettingsCard>().ToArray();
                var names = cards.Select(static card => card.FindVisible<TextBlock>().First(static text => text.TemplatedParent is not SymbolIcon)).ToArray();

                await Assert.That(cards).All(static card => card.HeaderIcon is not null || card.FindVisible<GeometryView>().Any()).Because(name);
                await Assert.That(names.Select(text => Math.Round(window.GetPlace(text).Left)).Distinct().Count()).IsEqualTo(1).Because(name);
            }
        }
    }

    [Test]
    [Arguments("General")]
    [Arguments("Geometry")]
    [Arguments("Face")]
    [Arguments("Mesh")]
    [Arguments("Curve")]
    [Arguments("Point")]
    public async Task Description_Setting_FitsInlineHelp(string name, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 3000);

        // Act
        window.OpenPage(name);

        // Assert
        await Assert.That(FindPage(window).FindVisible<TextBlock>().Select(static text => text.Text)).All(static text => text is not { Length: > MaxDescriptionLength });
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Page_Theme_HasReadableTexts(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = theme });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 1600);

        using (Assert.Multiple())
        {
            foreach (var name in PageNames.Concat(ShapePageNames))
            {
                // Act
                window.OpenPage(name);

                // Assert
                await Assert.That(TextContrast.Measure(window).Where(static text => text.Ratio < (text.IsIcon ? 3 : 4.5))).IsEmpty().Because(name);
            }
        }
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

    /// <summary>
    ///     Represents a page with one changed setting.
    /// </summary>
    private sealed class ChangedPage : SettingsPageViewModel
    {
        /// <inheritdoc />
        public override string Name => "Changed";

        /// <inheritdoc />
        public override Symbol Icon => Symbol.Settings;

        /// <summary>
        ///     Gets a value indicating whether the setting differs from its default.
        /// </summary>
        public bool IsChanged { get; private set; } = true;

        /// <inheritdoc />
        public override IRelayCommand RestoreDefaultsCommand => new RelayCommand(() => IsChanged = false);
    }
}
