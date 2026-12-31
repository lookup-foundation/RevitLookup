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
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Navigation;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.BottomPanel;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WindowAlignmentTests
{
    [Test]
    [MatrixDataSource]
    public async Task Header_EachSection_HasOneCenterLine([Matrix(WindowState.Normal, WindowState.Maximized)] WindowState state, [Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        DrawnTitleBarPlatform.Use();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, state, isPaneOpen, cancellationToken);

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);

            // Assert
            var centerLine = window.GetPlace(FindPaneButton(window)).Center.Y;
            var title = window.Layout.FindVisible<TextBlock>().First(text => text.Text == window.Layout.Header);
            var windowButtons = FindWindowButtons(window);

            using (Assert.Multiple())
            {
                await Assert.That(window.GetPlace(title).Center.Y).IsEqualTo(centerLine).Because($"the title of {section} is beside the button");
                await Assert.That(FindTools(window).Where(tool => window.GetPlace(tool).Center.Y != centerLine)).IsEmpty().Because($"the tools of {section} are beside the title");
                await Assert.That(windowButtons).Count().IsEqualTo(3);
                await Assert.That(windowButtons.Select(button => window.GetPlace(button).Center.Y)).All(center => center == centerLine);
                await Assert.That(windowButtons.Select(button => window.GetPlace(button).Bottom)).All(bottom => bottom <= window.FindIslands()[0].Top);
            }
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Header_PaneButton_HasSameDistanceToEachEdge([Matrix(WindowState.Normal, WindowState.Maximized)] WindowState state, [Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        DrawnTitleBarPlatform.Use();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenAsync(desktop, state, isPaneOpen, cancellationToken);

        // Assert
        var button = window.GetPlace(FindPaneButton(window));
        var islandTop = window.FindIslands()[0].Top;

        using (Assert.Multiple())
        {
            await Assert.That(button.Left).IsGreaterThan(0);
            await Assert.That(button.Top).IsEqualTo(button.Left);
            await Assert.That(islandTop - button.Bottom).IsEqualTo(button.Left);
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Content_EachSection_StartsOnLineOfFirstMenuItem([Matrix(WindowState.Normal, WindowState.Maximized)] WindowState state, [Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        DrawnTitleBarPlatform.Use();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, state, isPaneOpen, cancellationToken);
        var islandCount = 0;

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);

            // Assert
            var itemTop = window.GetPlace(FindMenuItemFill(window, Section.Model)).Top;
            var islands = window.FindIslands();
            islandCount = Math.Max(islandCount, islands.Count);

            await Assert.That(islands.Select(island => island.Top)).All(top => top == itemTop).Because($"the section is {section}");
        }

        await Assert.That(islandCount).IsEqualTo(3).Because("a section with a tree, content, and details is visible");
    }

    [Test]
    [Arguments(Section.Model)]
    [Arguments(Section.Application)]
    [Arguments(Section.Reference)]
    public async Task StatusBar_EachControl_IsInMiddleBetweenPanelsAndWindowEdge(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);

        // Assert
        var controls = FindStatusBar(window).FindVisible<Control>().Where(static control => control is Button or TextBlock).ToArray();
        var centerLine = (window.FindIslands()[0].Bottom + window.Bounds.Height) / 2;

        await Assert.That(controls).IsNotEmpty();
        await Assert.That(controls.Select(control => window.GetPlace(control).Center.Y)).All(center => center == centerLine);
    }

    [Test]
    public async Task StatusBar_ButtonWithFocus_ShowsWholeFocusRectangle(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var button = FindStatusBar(window).FindVisible<ToggleButton>().First();

        // Act
        button.Focus(NavigationMethod.Tab);
        ConnectedDesktop.Settle();

        // Assert
        var focusRectangle = window.GetPlace(AdornerLayer.GetAdornerLayer(button)!.Children.Single(adorner => AdornerLayer.GetAdornedElement(adorner) == button));

        using (Assert.Multiple())
        {
            await Assert.That(focusRectangle.Height).IsGreaterThan(button.Bounds.Height);
            await Assert.That(focusRectangle.Top).IsGreaterThanOrEqualTo(window.FindIslands()[0].Bottom);
            await Assert.That(focusRectangle.Bottom).IsLessThanOrEqualTo(window.Bounds.Height);
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task StatusBar_OpenObject_ShowsWholeStatus([Matrix(900, 1200)] double width, [Matrix(true, false)] bool isOutdated, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);

        if (isOutdated)
        {
            window.Inspector.CurrentStep!.MarkOutdated();
        }

        // Act
        window.Resize(width, height: 800);
        ConnectedDesktop.Settle();

        // Assert
        var statusBar = FindStatusBar(window);
        var status = statusBar.FindVisible<TextBlock>().Single(text => text.Text == window.Inspector.CurrentStep!.Status);
        var place = window.GetPlace(status);

        using (Assert.Multiple())
        {
            await Assert.That(status.TextLayout.Width).IsLessThanOrEqualTo(status.Bounds.Width);
            await Assert.That(place.Left).IsGreaterThan(statusBar.FindVisible<Button>().Max(button => window.GetPlace(button).Right));
            await Assert.That(place.Right).IsLessThanOrEqualTo(window.FindIslands().Max(static island => island.Right));
            await Assert.That(window.Bounds.Height - window.FindIslands()[0].Bottom).IsEqualTo(window.FindIslands()[0].Top).Because("the bar is as high as the header");
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task StatusBar_OpenObject_HasSameInsetsAtBothEnds([Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);

        // Act
        window.Drawer.IsOpen = isPaneOpen;
        ConnectedDesktop.Settle();

        // Assert
        var islands = window.FindIslands();
        var icon = window.GetPlace(window.FindTab("Events")!.FindVisible<SymbolIcon>().Single());
        var status = window.GetPlace(FindStatusBar(window).FindVisible<TextBlock>().Single(text => text.Text == window.Inspector.CurrentStep!.Status));

        await Assert.That(icon.Left - islands.Min(static island => island.Left)).IsEqualTo(16);
        await Assert.That(islands.Max(static island => island.Right) - status.Right).IsEqualTo(16);
    }

    [Test]
    [MatrixDataSource]
    public async Task StatusBar_EachSection_StartsAndEndsOnBordersOfIslands([Matrix(true, false)] bool isPaneOpen, [Matrix(true, false)] bool isPanelOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen, cancellationToken);
        window.BottomPanel.OpenTab = isPanelOpen ? BottomPanelTab.Events : null;
        ConnectedDesktop.Settle();

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);

            // Assert
            var islands = window.FindIslands();
            var left = islands.Min(static island => island.Left);
            var right = islands.Max(static island => island.Right);
            var bottom = islands.Max(static island => island.Bottom);
            var headerHeight = islands.Min(static island => island.Top);

            using (Assert.Multiple())
            {
                await Assert.That(window.Bounds.Width - right).IsEqualTo(4).Because($"the section is {section}");

                if (section is Section.Model or Section.Application or Section.Reference)
                {
                    await Assert.That(window.GetPlace(FindStatusBar(window))).IsEqualTo(new Rect(left, bottom, right - left, headerHeight)).Because($"the section is {section}");
                    await Assert.That(window.Bounds.Height - bottom).IsEqualTo(headerHeight).Because($"the section is {section}");
                }
                else
                {
                    await Assert.That(window.Bounds.Height - bottom).IsEqualTo(4).Because($"the section is {section}");
                }
            }
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task SectionMenu_EachSection_HasItemsOnSameLines([Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen, cancellationToken);
        var lines = FindMenuItemLines(window);

        // Act
        foreach (var openTab in (BottomPanelTab?[])[null, BottomPanelTab.Events])
        {
            window.BottomPanel.OpenTab = openTab;

            foreach (var section in Enum.GetValues<Section>())
            {
                window.Open(section);

                // Assert
                await Assert.That(FindMenuItemLines(window)).IsEquivalentTo(lines, CollectionOrdering.Matching).Because($"the section is {section}, and the open tab is {openTab}");
            }
        }
    }

    [Test]
    public async Task SectionMenu_ShowNames_LeavesItemsOnTheirLines(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen: false, cancellationToken);
        var lines = FindMenuItemLines(window);

        // Act
        window.Drawer.IsOpen = true;
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(FindMenuItemLines(window)).IsEquivalentTo(lines, CollectionOrdering.Matching);
    }

    [Test]
    [MatrixDataSource]
    public async Task SectionMenu_EachItem_HasSameSizeAndInsets([Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen, cancellationToken);

        // Assert
        var fills = Enum.GetValues<Section>().Select(section => FindMenuItemFill(window, section)).ToArray();
        var paneButton = window.GetPlace(FindPaneButton(window));
        var model = window.GetPlace(FindMenuItemFill(window, Section.Model));
        var application = window.GetPlace(FindMenuItemFill(window, Section.Application));
        var settings = window.GetPlace(FindMenuItemFill(window, Section.Settings));
        var about = window.GetPlace(FindMenuItemFill(window, Section.About));

        using (Assert.Multiple())
        {
            await Assert.That(fills.Select(fill => (window.GetPlace(fill).Left, window.GetPlace(fill).Size, fill.CornerRadius)).Distinct()).HasSingleItem();
            await Assert.That(model.Height).IsEqualTo(paneButton.Height);
            await Assert.That(about.Top - settings.Bottom).IsEqualTo(application.Top - model.Bottom);
            await Assert.That(window.Bounds.Height - about.Bottom).IsEqualTo(paneButton.Top).Because("the menu has the same distance to the upper and to the lower edge of the window");
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task StatusBar_EachButton_IsOnLineOfAbout([Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen, cancellationToken);

        // Assert
        var about = window.GetPlace(FindMenuItemFill(window, Section.About));
        var buttons = ((string[])["Events", "Profiler"]).Select(name => window.GetPlace(window.FindTab(name)!)).ToArray();
        var headerButton = window.Layout.FindVisible<ToggleButton>().Single(static button => button.Name is "RightPaneToggle");

        using (Assert.Multiple())
        {
            await Assert.That(buttons.Select(static button => button.Center.Y)).All(center => center == about.Center.Y);
            await Assert.That(buttons.Select(static button => button.Height)).All(height => height == headerButton.Bounds.Height);
            await Assert.That(window.Bounds.Height - about.Center.Y).IsEqualTo(window.GetPlace(headerButton).Center.Y).Because("the header and the bar are symmetric");
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task SectionMenu_EachSection_HasOneCenterLineOfIcons([Matrix(true, false)] bool isPaneOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen, cancellationToken);

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);

            // Assert
            var items = window.FindVisible<ListBoxItem>().Where(static item => item.DataContext is NavigationItem);
            var centers = items.Append<Control>(FindPaneButton(window)).Select(button => window.GetPlace(button.FindVisible<SymbolIcon>().First()).Center.X).ToArray();

            await Assert.That(centers).Count().IsEqualTo(8);
            await Assert.That(centers.Distinct()).HasSingleItem().Because($"the section is {section}");
        }
    }

    private static async Task<MainWindow> OpenAsync(ConnectedDesktop desktop, WindowState state, bool isPaneOpen, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.WindowState = state;
        window.Resize(width: 1400, height: 800);
        window.Drawer.IsOpen = isPaneOpen;
        ConnectedDesktop.Settle();

        return window;
    }

    private static ToggleButton FindPaneButton(MainWindow window)
    {
        return window.FindVisible<ToggleButton>().Single(button => button.Name is "PART_CompactPaneToggle");
    }

    private static ContentPresenter FindMenuItemFill(MainWindow window, Section section)
    {
        var item = window.FindVisible<ListBoxItem>().Single(item => item.DataContext is NavigationItem { Parameter: Section itemSection } && itemSection == section);

        return item.FindVisible<ContentPresenter>().First(presenter => presenter.Name is "PART_ContentPresenter");
    }

    private static (double Left, double Top, double Bottom)[] FindMenuItemLines(MainWindow window)
    {
        return Enum.GetValues<Section>().Select(section => window.GetPlace(FindMenuItemFill(window, section))).Select(static place => (place.Left, place.Top, place.Bottom)).ToArray();
    }

    private static StatusBarView FindStatusBar(MainWindow window)
    {
        return window.FindVisible<StatusBarView>().Single();
    }

    private static Control[] FindTools(MainWindow window)
    {
        var islandTop = window.FindIslands()[0].Top;

        return window.Layout.FindVisible<Control>().Where(control => control is Button or ComboBox or TextBox && window.GetPlace(control).Bottom <= islandTop).ToArray();
    }

    // The window draws its buttons beside its content, and not inside it
    private static Button[] FindWindowButtons(MainWindow window)
    {
        return ((Control)window.GetVisualParent()!).FindVisible<Button>().Where(button => button.FindAncestorOfType<MainWindow>() is null).ToArray();
    }
}
