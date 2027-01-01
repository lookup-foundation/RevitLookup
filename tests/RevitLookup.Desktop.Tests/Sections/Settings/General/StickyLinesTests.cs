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
using Avalonia.Input;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Sections.Reference;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.Placement;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections.Settings.General;

using TreeDataGrid = global::TreeDataGrid.Controls.A.TreeDataGrid;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class StickyLinesTests
{
    [Test]
    public async Task HasStickyLines_Change_AppliesToTreeAndListOfEachWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<SettingsFile<GeneralSettings>>();
        await OpenScrolledWindowAsync(desktop, cancellationToken);
        await desktop.ActivateDocumentAsync(await desktop.OpenDocumentAsync(cancellationToken), cancellationToken);
        await OpenScrolledWindowAsync(desktop, cancellationToken);
        var linesBefore = desktop.Windows.Select(FindLines).ToArray();

        // Act
        settings.Update(static current => current with { HasStickyLines = false });
        ConnectedDesktop.RunJobs();
        var linesOff = desktop.Windows.Select(FindLines).ToArray();
        settings.Update(static current => current with { HasStickyLines = true });
        ConnectedDesktop.RunJobs();
        var linesOn = desktop.Windows.Select(FindLines).ToArray();

        // Assert
        await Assert.That(linesBefore).IsEquivalentTo(["Snowdon Towers Sample Architectural.rvt; Element", "Project1; Element"], CollectionOrdering.Matching);
        await Assert.That(linesOff).IsEquivalentTo(["; ", "; "]);
        await Assert.That(linesOn).IsEquivalentTo(linesBefore, CollectionOrdering.Matching);
    }

    [Test]
    public async Task HasStickyLines_Off_HidesClassInReference(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("BuiltInCategory");
        window.Press(PhysicalKey.ArrowRight);
        window.Press(PhysicalKey.PageDown);
        window.Press(PhysicalKey.PageDown);
        var countBefore = window.FindStickyTreeRows().Count();

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static current => current with { HasStickyLines = false });
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(countBefore).IsEqualTo(1);
        await Assert.That(window.FindStickyTreeRows()).IsEmpty();
    }

    [Test]
    public async Task MaxStickyLineCount_One_ShowsOnlyDocumentAtTopOfTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Materials")[^1]);
        window.Resize(WindowPlacement.MinimumWidth, WindowPlacement.MinimumHeight);
        await window.WaitForObjectAsync(cancellationToken);
        ((ScrollViewer)window.RowList.Scroll!).ScrollToEnd();
        ConnectedDesktop.RunJobs();
        var linesBefore = FindLines(window);

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static current => current with { MaxStickyLineCount = 1 });
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(linesBefore).IsEqualTo("Snowdon Towers Sample Architectural.rvt, Materials; Element");
        await Assert.That(FindLines(window)).IsEqualTo("Snowdon Towers Sample Architectural.rvt; Element");
    }

    /// <summary>
    ///     Opens the window of the active document and scrolls its tree and its list to the end.
    /// </summary>
    private static async Task OpenScrolledWindowAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Materials")[0]);
        window.Resize(WindowPlacement.MinimumWidth, WindowPlacement.MinimumHeight);
        await window.WaitForObjectAsync(cancellationToken);
        ((ScrollViewer)window.FindVisible<TreeDataGrid>().Single().Scroll!).ScrollToEnd();
        ((ScrollViewer)window.RowList.Scroll!).ScrollToEnd();
        await window.WaitForRowsAsync(cancellationToken);
    }

    private static string FindLines(LookupWindow window)
    {
        return $"{string.Join(", ", window.FindStickyRows().Select(static row => row.Name))}; {(window.FindStickyHeader()?.Content as GroupRow)?.Name}";
    }
}
