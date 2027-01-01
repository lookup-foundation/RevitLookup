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
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Rows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class NameWidthTests
{
    [Test]
    [Arguments(40)]
    [Arguments(-40)]
    public async Task NameWidth_DragOfSplitter_ChangesByDistance(double distance, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var width = FindRows(window).NameWidth;

        // Act
        DragSplitter(window, distance);

        // Assert
        await Assert.That(FindRows(window).NameWidth).IsEqualTo(width + distance);
    }

    [Test]
    public async Task NameWidth_ArrowKeys_Changes(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var width = FindRows(window).NameWidth;
        FindSplitter(window).Focus(NavigationMethod.Tab);

        // Act
        window.Press(PhysicalKey.ArrowRight);
        var widthAfterRight = FindRows(window).NameWidth;
        window.Press(PhysicalKey.ArrowLeft);

        // Assert
        await Assert.That(widthAfterRight).IsGreaterThan(width);
        await Assert.That(FindRows(window).NameWidth).IsEqualTo(width);
    }

    [Test]
    public async Task NameWidth_DoubleClickOnSplitter_ReturnsToWidthOfNames(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var width = FindRows(window).NameWidth;
        DragSplitter(window, distance: 40);

        // Act
        DragSplitter(window, distance: 0);
        DragSplitter(window, distance: 0);

        // Assert
        await Assert.That(FindRows(window).NameWidth).IsEqualTo(width);
    }

    [Test]
    public async Task NameWidth_DragToEdgeOfList_LeavesSpaceForValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var list = window.GetBounds(FindRows(window));

        // Act
        DragSplitter(window, distance: list.Width);

        // Assert
        await Assert.That(list.Right - window.GetBounds(FindSplitter(window)).Right).IsGreaterThanOrEqualTo(RowListView.MinValueWidth);
    }

    private static async Task<LookupWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1600, height: 700);
        await window.WaitForMembersAsync(cancellationToken);

        return window;
    }

    private static RowListView FindRows(LookupWindow window)
    {
        return window.FindVisible<RowListView>().Single();
    }

    private static PropertySizer FindSplitter(LookupWindow window)
    {
        return FindRows(window).FindVisible<PropertySizer>().Single();
    }

    private static void DragSplitter(LookupWindow window, double distance)
    {
        window.Drag(window.GetBounds(FindSplitter(window)).Center, new Vector(distance, y: 0));
    }
}
