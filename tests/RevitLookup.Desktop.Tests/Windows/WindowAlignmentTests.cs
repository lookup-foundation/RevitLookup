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
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Navigation;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Windows;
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
    [Arguments(Section.Revit)]
    public async Task Footer_LastMenuItem_HasOneCenterLine(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);

        // Assert
        var islandBottom = window.FindIslands()[0].Bottom;
        var footerButtons = window.Layout.FindVisible<ToggleButton>().Where(button => window.GetPlace(button).Top >= islandBottom).ToArray();
        var centerLine = window.GetPlace(FindMenuItemFill(window, Section.About)).Center.Y;

        await Assert.That(footerButtons).IsNotEmpty();
        await Assert.That(footerButtons.Select(button => window.GetPlace(button).Center.Y)).All(center => center == centerLine);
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
