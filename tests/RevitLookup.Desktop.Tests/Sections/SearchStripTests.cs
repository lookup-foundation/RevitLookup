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
using Avalonia.Media;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Reference;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SearchStripTests
{
    private const double NarrowWidth = 800;
    private const double Height = 560;
    private const double MinToolWidth = 32;

    [Test]
    [Arguments(200, true)]
    [Arguments(267, true)]
    [Arguments(268, false)]
    [Arguments(600, false)]
    public async Task SearchBox_WidthOfStrip_BecomesButtonBelowSmallestWidth(double width, bool isCollapsed)
    {
        // Arrange
        var strip = new SearchStrip
        {
            Width = width,
            SearchBox = new TextBox(),
            Content = new Border { Width = 60, Height = 32 },
            EndTools = new Border { Width = 32, Height = 32 }
        };
        var window = new Window { Content = strip };

        // Act
        window.Show();
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(strip.IsSearchCollapsed).IsEqualTo(isCollapsed);
            await Assert.That(strip.SearchBox.IsEffectivelyVisible).IsEqualTo(!isCollapsed);
            await Assert.That(FindSearchButton(strip).IsEffectivelyVisible).IsEqualTo(isCollapsed);
            await Assert.That(((Control)strip.Content).IsEffectivelyVisible).IsTrue();
            await Assert.That(((Control)strip.EndTools).IsEffectivelyVisible).IsTrue();
        }

        window.Close();
    }

    [Test]
    public async Task OpenSearch_NarrowStrip_TakesPlaceOfTools(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RequestNarrowWindowAsync(desktop, cancellationToken);
        var strip = FindMemberStrip(window);
        var isCollapsed = strip.IsSearchCollapsed;

        // Act
        window.Press(PhysicalKey.F, RawInputModifiers.Control);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isCollapsed).IsTrue();
            await Assert.That(strip.SearchBox!.IsKeyboardFocusWithin).IsTrue();
            await Assert.That(strip.SearchBox.Bounds.Width).IsEqualTo(strip.Bounds.Width);
            await Assert.That(((Control)strip.EndTools!).IsEffectivelyVisible).IsFalse();
        }
    }

    [Test]
    public async Task OpenSearch_EscapeKey_ClosesSearchAndPreservesText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RequestNarrowWindowAsync(desktop, cancellationToken);
        var strip = FindMemberStrip(window);
        window.Press(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("wall");
        ConnectedDesktop.Settle();

        // Act
        window.Press(PhysicalKey.Escape);

        // Assert
        var button = FindSearchButton(strip);

        using (Assert.Multiple())
        {
            await Assert.That(strip.IsSearchOpen).IsFalse();
            await Assert.That(button.IsFocused).IsTrue();
            await Assert.That(strip.SearchBox!.Text).IsEqualTo("wall");
            await Assert.That(ToolTip.GetTip(button)).IsEqualTo("Search (Ctrl+F): wall");
            await Assert.That(button.FindVisible<SymbolIcon>().Single().Foreground).IsEqualTo((IBrush?)button.FindResource(button.ActualThemeVariant, "AccentTextFillColorPrimaryBrush"));
        }
    }

    [Test]
    public async Task OpenSearch_FocusMovesToList_ClosesSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RequestNarrowWindowAsync(desktop, cancellationToken);
        var strip = FindMemberStrip(window);
        window.Press(PhysicalKey.F, RawInputModifiers.Control);
        var isOpen = strip.IsSearchOpen;

        // Act
        window.RowList.Focus();
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isOpen).IsTrue();
            await Assert.That(strip.IsSearchOpen).IsFalse();
            await Assert.That(((Control)strip.EndTools!).IsEffectivelyVisible).IsTrue();
        }
    }

    [Test]
    public async Task IsSearchCollapsed_FocusedSearchInShrinkingWindow_RemainsVisible(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);
        window.Resize(width: 1000, Height);
        window.Drawer.IsOpen = true;
        ConnectedDesktop.Settle();
        window.Press(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("w");

        // Act
        window.Resize(NarrowWidth, Height);
        var strip = FindMemberStrip(window);
        await window.WaitAsync(() => strip.IsSearchCollapsed, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(strip.IsSearchCollapsed).IsTrue();
            await Assert.That(strip.SearchBox!.IsEffectivelyVisible).IsTrue();
            await Assert.That(strip.SearchBox.IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task IsSearchOpen_TreeSearchWithText_RemainsOpenAfterLossOfFocus(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RequestNarrowWindowAsync(desktop, cancellationToken);
        window.Press(PhysicalKey.K, RawInputModifiers.Control);
        window.KeyTextInput("wall");

        // Act
        window.RowList.Focus();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Layout.IsSideSearchOpen).IsTrue().Because("the closing of the tree search removes the filter");
    }

    [Test]
    [Arguments(800)]
    [Arguments(900)]
    [Arguments(1000)]
    public async Task EndTools_MembersInReference_AreCompletelyVisible(double width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);

        // Act
        window.Resize(width, Height);

        // Assert
        var filterButton = window.FindVisible<Button>().Single(button => AutomationProperties.GetName(button) is "Filter and sort");
        var detailsButton = window.FindVisible<Button>().Single(button => AutomationProperties.GetName(button) is "Details");

        await Assert.That(window.GetPlace(filterButton).Right).IsLessThanOrEqualTo(window.GetPlace(detailsButton).X);
        await Assert.That(filterButton.Bounds.Width).IsEqualTo(filterButton.DesiredSize.Width);
    }

    [Test]
    [Arguments(800, ComparisonLayout.List)]
    [Arguments(900, ComparisonLayout.List)]
    [Arguments(1000, ComparisonLayout.List)]
    [Arguments(800, ComparisonLayout.Table)]
    [Arguments(900, ComparisonLayout.Table)]
    [Arguments(1000, ComparisonLayout.Table)]
    public async Task EndTools_ComparisonWithDetails_AreCompletelyVisible(double width, ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(20)]);
        await window.WaitForSetAsync(objectCount: 20, cancellationToken);
        window.Inspector.Comparison.Layout = layout;

        // Act
        window.Resize(width, Height);
        window.Press(PhysicalKey.F4);

        // Assert
        var tools = new[] { "List", "Table", "Charts", "Filter and sort", "Details" }.Select(name => window.FindVisible<ContentControl>().First(tool => AutomationProperties.GetName(tool) == name)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(window.Layout.IsDetailsVisible).IsTrue();
            await Assert.That(tools).All(tool => window.GetPlace(tool).Right <= width && tool.Bounds.Width >= MinToolWidth);
            await Assert.That(tools.Zip(tools.Skip(1))).All(pair => window.GetPlace(pair.First).Right <= window.GetPlace(pair.Second).X);
        }
    }

    // With the open menu of the sections, the header is too narrow for the text box
    private static async Task<MainWindow> RequestNarrowWindowAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);
        window.Resize(NarrowWidth, Height);
        window.Drawer.IsOpen = true;
        await window.WaitAsync(() => FindMemberStrip(window).IsSearchCollapsed, cancellationToken);

        return window;
    }

    private static SearchStrip FindMemberStrip(MainWindow window)
    {
        return window.Layout.SearchBox!.FindAncestorOfType<SearchStrip>()!;
    }

    private static Button FindSearchButton(SearchStrip strip)
    {
        return strip.GetVisualDescendants().OfType<Button>().First(button => button.Name is "PART_SearchButton");
    }
}
