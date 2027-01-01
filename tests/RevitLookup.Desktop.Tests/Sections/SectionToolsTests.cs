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

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SectionToolsTests
{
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
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Layout.IsLeftPaneSearchOpen).IsTrue().Because("the closing of the tree search removes the filter");
    }

    private static async Task<LookupWindow> RequestNarrowWindowAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);
        window.Resize(window.MinWidth, window.MinHeight);
        window.Drawer.IsOpen = true;
        await window.WaitAsync(() => !FindMemberToolbar(window).SearchBox!.IsEffectivelyVisible, cancellationToken);

        return window;
    }

    private static SearchToolbar FindMemberToolbar(LookupWindow window)
    {
        return window.Layout.SearchBox!.FindAncestorOfType<SearchToolbar>()!;
    }
}
