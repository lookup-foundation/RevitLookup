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
    private const double StatusBarHeight = 34;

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
    [Arguments(Section.Revit)]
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
            await Assert.That(place.Right).IsLessThanOrEqualTo(width);
            await Assert.That(window.Bounds.Height - window.FindIslands()[0].Bottom).IsEqualTo(StatusBarHeight);
        }
    }

    [Test]
    public async Task StatusBar_OpenObject_HasSameInsetsAtBothEnds(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);

        // Assert
        var icon = window.GetPlace(window.FindTab("Events")!.FindVisible<SymbolIcon>().Single());
        var status = window.GetPlace(FindStatusBar(window).FindVisible<TextBlock>().Single(text => text.Text == window.Inspector.CurrentStep!.Status));

        await Assert.That(icon.Left).IsEqualTo(16);
        await Assert.That(window.Bounds.Width - status.Right).IsEqualTo(icon.Left);
    }

    [Test]
    [MatrixDataSource]
    public async Task SectionMenu_EachSection_EndsAboveStatusBar([Matrix(true, false)] bool isPaneOpen, [Matrix(true, false)] bool isPanelOpen, CancellationToken cancellationToken)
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
            await Assert.That(window.GetPlace(FindMenuItemFill(window, Section.About)).Bottom).IsEqualTo(window.Bounds.Height - StatusBarHeight).Because($"the section is {section}");
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Section_WithAndWithoutStatusBar_EndsAboveBarOrWindowEdge([Matrix] Section section, [Matrix(true, false)] bool isPanelOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.BottomPanel.OpenTab = isPanelOpen ? BottomPanelTab.Events : null;

        // Act
        window.Open(section);

        // Assert
        var islands = window.FindIslands();
        var rightInset = window.Bounds.Width - islands.Max(static island => island.Right);
        var expectedInset = section is Section.Model or Section.Revit or Section.Reference ? StatusBarHeight : rightInset;

        await Assert.That(rightInset).IsEqualTo(4);
        await Assert.That(window.Bounds.Height - islands.Max(static island => island.Bottom)).IsEqualTo(expectedInset);
    }

    [Test]
    [MatrixDataSource]
    public async Task LeftColumn_EachSection_HasOneCenterLineOfIcons([Matrix(true, false)] bool isPaneOpen, [Matrix(true, false)] bool isPanelOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, WindowState.Normal, isPaneOpen, cancellationToken);
        window.BottomPanel.OpenTab = isPanelOpen ? BottomPanelTab.Events : null;
        ConnectedDesktop.Settle();
        var places = FindIcons(window);
        var eventsPlace = window.GetPlace(window.FindTab("Events")!.FindVisible<SymbolIcon>().Single());

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);

            // Assert
            await Assert.That(places).Count().IsEqualTo(8);
            await Assert.That(places.Append(eventsPlace).Select(place => place.Center.X)).All(center => center == places[0].Center.X);
            await Assert.That(FindIcons(window)).IsEquivalentTo(places, CollectionOrdering.Matching).Because($"the icons have one place, also in {section}");
        }

        static Rect[] FindIcons(MainWindow window)
        {
            Control[] buttons = [FindPaneButton(window), .. window.FindVisible<ListBoxItem>().Where(item => item.DataContext is NavigationItem)];

            return [.. buttons.Select(button => window.GetPlace(button.FindVisible<SymbolIcon>().First()))];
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
