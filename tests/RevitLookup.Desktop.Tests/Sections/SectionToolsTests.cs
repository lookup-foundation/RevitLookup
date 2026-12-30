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
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Reference;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SectionToolsTests
{
    private const double NarrowWidth = 800;
    private const double Height = 560;
    private const double MinToolWidth = 32;

    [Test]
    public async Task OpenSearch_NarrowWindow_TakesPlaceOfTools(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RequestNarrowWindowAsync(desktop, cancellationToken);
        var toolbar = FindMemberToolbar(window);
        var isCollapsed = !toolbar.SearchBox!.IsEffectivelyVisible;

        // Act
        window.Press(PhysicalKey.F, RawInputModifiers.Control);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isCollapsed).IsTrue();
            await Assert.That(toolbar.SearchBox!.IsKeyboardFocusWithin).IsTrue();
            await Assert.That(toolbar.SearchBox.Bounds.Width).IsEqualTo(toolbar.Bounds.Width);
            await Assert.That(((Control)toolbar.EndTools!).IsEffectivelyVisible).IsFalse();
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
        await Assert.That(window.Layout.IsLeftPaneSearchOpen).IsTrue().Because("the closing of the tree search removes the filter");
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
            await Assert.That(window.Layout.IsRightPaneVisible).IsTrue();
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
        await window.WaitAsync(() => !FindMemberToolbar(window).SearchBox!.IsEffectivelyVisible, cancellationToken);

        return window;
    }

    private static SearchToolbar FindMemberToolbar(MainWindow window)
    {
        return window.Layout.SearchBox!.FindAncestorOfType<SearchToolbar>()!;
    }
}
