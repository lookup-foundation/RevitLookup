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
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Workspace;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Workspace;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class BottomPanelViewTests
{
    [Test]
    public async Task Toggle_EventsButton_ShowsPanelInBothSections(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Model);
        var islandCount = window.FindIslands().Count;

        // Act
        window.Click(FindTab(window, "Events"));
        var modelIslands = window.FindIslands();
        window.Open(Section.Revit);
        var revitIslands = window.FindIslands();
        window.Click(FindTab(window, "Events"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(modelIslands).Count().IsEqualTo(islandCount + 1);
            await Assert.That(modelIslands[^1].Height).IsEqualTo(288);
            await Assert.That(revitIslands[^1]).IsEqualTo(modelIslands[^1]);
            await Assert.That(window.FindVisible<BottomPanelView>()).IsEmpty();
        }
    }

    [Test]
    public async Task Splitter_Drag_ChangesHeightAndSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 900);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.Settle();
        var place = window.GetPlace(window.Layout.FindVisible<GridSplitter>().Single(splitter => splitter.Name is "PART_BottomPaneSplitter")).Center;

        // Act
        window.MouseDown(place, MouseButton.Left);
        window.MouseMove(place - new Point(0, 60), RawInputModifiers.LeftMouseButton);
        window.MouseUp(place - new Point(0, 60), MouseButton.Left);
        ConnectedDesktop.Settle();
        window.Open(Section.Revit);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindIslands()[^1].Height).IsEqualTo(348);
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "BottomPanel.json"), cancellationToken)).Contains("348");
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Splitter_LongestWayInEachDirection_PreservesMinimumOfEachIsland(bool hasKeyboard, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.Settle();
        var splitter = window.Layout.FindVisible<GridSplitter>().Single(splitter => splitter.Name is "PART_BottomPaneSplitter");

        // Act
        window.MoveSplitter(splitter, new Vector(0, -800), hasKeyboard);
        var islandsAtTop = window.FindIslands();
        window.MoveSplitter(splitter, new Vector(0, 800), hasKeyboard);
        var islandsAtBottom = window.FindIslands();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(islandsAtTop.Concat(islandsAtBottom).Select(island => island.Height)).All(height => height >= 170);
            await Assert.That(islandsAtTop[^1].Height).IsGreaterThan(islandsAtBottom[^1].Height);
            await Assert.That(islandsAtTop[^1].Bottom).IsEqualTo(islandsAtBottom[^1].Bottom);
        }
    }

    [Test]
    public async Task Resize_SmallestWindow_PreservesMinimumOfEachIsland(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.BottomPanel.Height = 600;
        window.BottomPanel.OpenTab = BottomPanelTab.Events;

        // Act
        window.Resize(window.MinWidth, window.MinHeight);
        var islands = window.FindIslands();
        window.Resize(width: 1200, height: 1100);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(islands.Select(island => island.Height)).All(height => height >= 170);
            await Assert.That(islands[^1].Bottom).IsLessThanOrEqualTo(window.MinHeight);
            await Assert.That(window.FindIslands()[^1].Height).IsEqualTo(600).Because("the window has place for the height of the settings again");
        }
    }

    private static ToggleButton FindTab(MainWindow window, string name)
    {
        return window.FindVisible<WorkspaceStatusView>().Single().FindVisible<ToggleButton>().Single(button => button.FindVisible<TextBlock>().Any(text => text.Text == name));
    }
}
