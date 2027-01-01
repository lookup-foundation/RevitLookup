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


using Avalonia.Input;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer.Rows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DocumentRowTests
{
    [Test]
    public async Task Load_TwoDocuments_ExpandsDocumentOfWindowAtTop(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var (window, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        window.Resize(width: 1400, height: 2000);
        await window.WaitForRowsAsync(cancellationToken);
        await projectWindow.WaitForRowsAsync(cancellationToken);

        // Assert
        var document = desktop.Addin.Revit.Session.Documents[0];
        var project = desktop.Addin.Revit.Session.ActiveDocument!;

        await Assert.That(GetDocuments(window)).IsEquivalentTo([(document.Id, true), (project.Id, false)], CollectionOrdering.Matching);
        await Assert.That(GetDocuments(projectWindow)).IsEquivalentTo([(project.Id, true), (document.Id, false)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Refresh_ChangedExpandedStates_PreservesOrderAndExpandedStates(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (_, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var project = desktop.Addin.Revit.Session.ActiveDocument!;
        await projectWindow.WaitForRowsAsync(cancellationToken);
        await projectWindow.ExpandAsync(FindDocumentRow(projectWindow, document), cancellationToken);
        await projectWindow.SelectAsync(FindDocumentRow(projectWindow, project), cancellationToken);
        projectWindow.Press(PhysicalKey.ArrowLeft);

        // Act
        projectWindow.Press(PhysicalKey.F5);
        await projectWindow.WaitForRowsAsync(cancellationToken);
        await desktop.ActivateDocumentAsync(document, cancellationToken);
        await projectWindow.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(GetDocuments(projectWindow)).IsEquivalentTo([(project.Id, false), (document.Id, true)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Search_MatchesInTwoDocuments_ShowsDocumentOfWindowAtTop(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (_, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var project = desktop.Addin.Revit.Session.ActiveDocument!;

        // Act
        await projectWindow.SearchAsync("Level 2", cancellationToken);

        // Assert
        await Assert.That(GetDocuments(projectWindow)).IsEquivalentTo([(project.Id, true), (document.Id, true)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Select_RowsOfTwoDocuments_ComparesElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (_, projectWindow) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[0];
        var project = desktop.Addin.Revit.Session.ActiveDocument!;
        projectWindow.Resize(width: 1400, height: 2000);
        await projectWindow.WaitForRowsAsync(cancellationToken);
        var projectLevel = await FindLevelAsync(project);
        await projectWindow.ExpandAsync(FindDocumentRow(projectWindow, document), cancellationToken);
        var level = await FindLevelAsync(document);

        // Act
        await projectWindow.SelectAsync(projectLevel, cancellationToken);
        await projectWindow.SelectAsync(level, cancellationToken, RawInputModifiers.Control);
        await projectWindow.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);

        // Assert
        await Assert.That(projectWindow.Explorer.ObjectPath.SelectedObjects.Select(static selectedObject => selectedObject.Element!.DocumentId)).IsEquivalentTo([project.Id, document.Id]);
        await Assert.That(projectWindow.Title).IsEqualTo($"{project.Name} - RevitLookup");

        async Task<ExplorerRow> FindLevelAsync(SampleDocument levelDocument)
        {
            var group = projectWindow.FindRows().Single(row => row.Name is "Levels" && row.Parent == FindDocumentRow(projectWindow, levelDocument));
            await projectWindow.ExpandAsync(group, cancellationToken);

            return group.Children[0];
        }
    }

    private static IEnumerable<(string DocumentId, bool IsExpanded)> GetDocuments(LookupWindow window)
    {
        var rows = window.FindRows();

        return rows.Where(row => row.Content?.DocumentId is not null).Select(row => (row.Content!.DocumentId!, rows.Any(child => child.Parent == row)));
    }

    private static ExplorerRow FindDocumentRow(LookupWindow window, SampleDocument document)
    {
        return window.FindRows().Single(row => row.Content?.DocumentId == document.Id);
    }
}
