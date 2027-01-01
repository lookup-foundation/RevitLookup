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
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Trees;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using TreeDataGrid.Controls.A.Primitives;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

using TreeDataGrid = global::TreeDataGrid.Controls.A.TreeDataGrid;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ExplorerViewTests
{
    [Test]
    public async Task Search_NameOfWallType_ShowsOnlyObjectsWithName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var name = desktop.Walls[0].Name;
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        var expectedCount = document.Elements.Concat(document.ElementTypes).Count(element => element.Name == name);

        // Act
        await window.SearchAsync(name, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.Root.Children).Count().IsEqualTo(expectedCount);
        await Assert.That(window.FindRows().Where(static row => row.Object is not null)).All(row => row.Name == name);
    }

    [Test]
    public async Task HasDocument_LargeModelOpens_ReadsOnlyFirstLevel(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Large);
        var elementCount = desktop.Addin.Revit.Session.ActiveDocument!.Elements.Count();
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await window.WaitAsync(() => !window.Explorer.HasDocument, cancellationToken);

        // Act
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        await window.WaitAsync(() => window.Explorer.HasDocument, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(elementCount).IsGreaterThanOrEqualTo(300_000);
        var groups = window.Explorer.Tree.Root.Children.Single().Children;
        await Assert.That(groups).IsNotEmpty().And.All(row => row.IsLoaded);
        await Assert.That(groups.SelectMany(row => row.Children)).IsNotEmpty().And.All(row => !row.IsLoaded);
    }

    [Test]
    public async Task IsWindowVisible_ClosedWindow_RequestsSelectionAfterItOpensAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls");
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);
        var session = desktop.GetService<RevitSession>();

        // Act
        window.Close();
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() => session.GetSelection(window.ViewModel.Document.Id!).Count > 0, cancellationToken);
        var elementIdsWhileHidden = window.SelectedElementIds.ToArray();
        await desktop.RequestWindowAsync(cancellationToken);
        await window.Explorer.SelectionTracker.OpenSelectionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(elementIdsWhileHidden).IsEquivalentTo(new long?[] { walls[0].Id });
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { walls[1].Id });
    }

    [Test]
    public async Task IsWindowVisible_CommandOfRevitOpensClosedWindow_ShowsObjectOfCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls");
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var session = desktop.GetService<RevitSession>();
        window.Close();
        desktop.Addin.Selection.Select([walls[0]]);
        await window.WaitAsync(() => session.GetSelection(window.ViewModel.Document.Id!).Count > 0, cancellationToken);

        // Act
        await desktop.RequestWindowAsync(cancellationToken, walls[1]);
        await window.WaitAsync(() => window.SelectedElementIds.Contains(walls[1].Id), cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { walls[1].Id });
    }

    [Test]
    public async Task IsWindowVisible_ElementDeletedWhileWindowIsClosed_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForObjectAsync(cancellationToken);
        var hasModelChanged = false;
        desktop.GetService<RevitSession>().ModelChanged += (_, _) => hasModelChanged = true;
        window.Close();
        ModelCommands.Delete(desktop.Addin.Revit, [wall]);
        await window.WaitAsync(() => hasModelChanged, cancellationToken);
        var failureWhileHidden = window.Inspector.CurrentStep!.Failure;

        // Act
        await desktop.RequestWindowAsync(cancellationToken);
        await window.Explorer.DescribeSelectionAsync().WaitAsync(cancellationToken);
        await window.WaitAsync(() => !window.IsReplacing && !window.Inspector.CurrentStep!.IsLoading, cancellationToken);

        // Assert
        await Assert.That(failureWhileHidden).IsNull();
        await Assert.That(window.Inspector.CurrentStep!.Failure?.Title).IsEqualTo("The object is deleted");
    }

    [Test]
    public async Task IsWindowVisible_ElementDeletedWhileWindowIsClosed_RemovesItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Where(wall => wall.Name == desktop.Walls[0].Name).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var branch = window.Explorer.Tree.SelectedRows.Single().Parent!;
        await window.ScrollToAsync(branch.Children[^1], cancellationToken);
        window.Close();
        var requestCount = CountTreeRequests(desktop);
        ModelCommands.Delete(desktop.Addin.Revit, [walls[1]]);
        await window.WaitAsync(() => window.Explorer.Loader.IsLoadingDeferred, cancellationToken);
        var requestCountWhileHidden = CountTreeRequests(desktop);

        // Act
        await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitAsync(() => window.Explorer.Loader is { Loading.IsCompleted: true, IsLoadingPages: false }, cancellationToken);

        // Assert
        await Assert.That(requestCountWhileHidden).IsEqualTo(requestCount);
        await Assert.That(branch.Children.Select(static row => row.Name!)).IsEquivalentTo(walls.Where((_, index) => index != 1).Select(static wall => $"{wall.Id}"));
    }

    [Test]
    public async Task IsWindowVisible_ElementAddedWhileWindowIsClosed_AddsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Where(wall => wall.Name == desktop.Walls[0].Name).ToArray();
        ModelCommands.Delete(desktop.Addin.Revit, [walls[1]]);
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var branch = window.Explorer.Tree.SelectedRows.Single().Parent!;
        await window.ScrollToAsync(branch.Children[^1], cancellationToken);
        window.Close();
        var rowCount = branch.Children.Length;
        desktop.Addin.Revit.Undo();
        await window.WaitAsync(() => window.Explorer.Loader.IsLoadingDeferred, cancellationToken);

        // Act
        await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitAsync(() => window.Explorer.Loader is { Loading.IsCompleted: true, IsLoadingPages: false }, cancellationToken);

        // Assert
        await Assert.That(rowCount).IsEqualTo(walls.Length - 1);
        await Assert.That(branch.Children.Select(static row => row.Name!)).IsEquivalentTo(walls.Select(static wall => $"{wall.Id}"));
    }

    [Test]
    public async Task Click_RangeAfterObjectOfRevit_SelectsRowsFromItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[2]);
        await window.WaitForObjectAsync(cancellationToken);
        var rows = window.FindRows();
        var position = rows.ToList().IndexOf(window.Explorer.Tree.SelectedRows.Single());

        // Act
        window.Click(rows[position - 1], RawInputModifiers.Shift);

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([rows[position - 1], rows[position]]);
    }

    [Test]
    public async Task Grouping_SeveralSelectedElements_SelectsSameElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Grids"), cancellationToken);
        var branch = window.FindRow("Grids");
        await window.SelectAsync(branch.Children[0], cancellationToken);
        await window.SelectAsync(branch.Children[2], cancellationToken, RawInputModifiers.Control);
        var elementIds = window.SelectedElementIds.ToArray();

        // Act
        window.FindVisible<ExplorerView>().Single().FindVisible<Segmented>().Single().SelectedIndex = (int)TreeGrouping.Class;
        await window.Explorer.Loader.Loading.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var elementIdsAfterChange = window.SelectedElementIds.ToArray();
        window.Explorer.Tree.Toggle(window.FindRow("Grid"));
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count > 0, cancellationToken);

        // Assert
        await Assert.That(elementIds).Count().IsEqualTo(2);
        await Assert.That(elementIdsAfterChange).IsEquivalentTo(elementIds);
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(elementIds);
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(row => row.Object?.Element?.ElementId)).IsEquivalentTo(elementIds);
    }

    [Test]
    public async Task PickButton_Tip_NamesEachObjectOfMenu(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var button = window.FindVisible<Button>().Single(static button => AutomationProperties.GetName(button) == "Pick in Revit");

        // Act
        var tip = (string)ToolTip.GetTip(button)!;

        // Assert
        foreach (var item in ((MenuFlyout)button.Flyout!).Items.OfType<MenuItem>())
        {
            await Assert.That(tip).Contains((string)item.Header!, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Test]
    public async Task Pick_EscapeInRevit_ShowsPreviousObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);

        // Act
        window.Explorer.PickCommand.Execute(PickKind.Face);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is PickKind.Face, cancellationToken);
        var prompts = window.FindVisible<TextBlock>().Select(textBlock => textBlock.Text).ToArray();
        desktop.Addin.Selection.CompletePick(isCanceled: true);
        await window.Explorer.PickCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(prompts).Contains("Pick a face in Revit");
        await Assert.That(window.Explorer.SelectionTracker.ActivePick).IsNull();
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { wall.Id });
    }

    [Test]
    public async Task Pick_ObjectInRevit_OpensObject(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Explorer.PickCommand.Execute(PickKind.Face);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);
        timeProvider.Advance(RevitQueue.WaitNoticeTime);
        ConnectedDesktop.RunJobs();
        var isWaiting = window.Explorer.IsWaiting;
        desktop.Addin.Selection.CompletePick(isCanceled: false);
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        await Assert.That(isWaiting).IsFalse();
        await Assert.That(window.Explorer.ObjectPath.SelectedObjects.Single().Type).EndsWith("Face");
    }

    [Test]
    public async Task Pick_EscapeInWindow_EndsPickInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Explorer.PickCommand.Execute(PickKind.Edge);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is null && window.Explorer.SelectionTracker.ActivePick is null, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Search_ColumnOfSpreadsheet_FindsEachElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        SampleElement[] elements = [document.GetElements("Doors")[1], document.GetElements("Rooms")[3], document.GetElements("Walls")[7]];
        await window.Clipboard!.SetTextAsync($"{elements[0].Id}\r\n{elements[1].UniqueId}\r\n{elements[2].Id}\r\n");

        // Act
        window.Press(PhysicalKey.K, RawInputModifiers.Control);
        window.Press(PhysicalKey.V, RawInputModifiers.Control);
        await window.WaitAsync(() => window.Explorer.SearchText.Length > 0, cancellationToken);
        window.Press(PhysicalKey.Enter);
        await window.Explorer.OpenMatchCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(window.Explorer.SearchText).IsEqualTo($"{elements[0].Id}, {elements[1].UniqueId}, {elements[2].Id}");
        await Assert.That(window.FindRows().Select(row => row.Name)).IsEquivalentTo(elements.Select(string? (element) => element.Name));
    }

    [Test]
    public async Task Search_NewText_CancelsPreviousSearch(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var explorer = window.Explorer;
        await desktop.ChangeDelayAsync(TimeSpan.FromSeconds(1), cancellationToken);

        // Act
        explorer.SearchText = "Wall";
        timeProvider.Advance(ExplorerViewModel.SearchDelay);
        await window.WaitAsync(() => desktop.Addin.IsWaiting(requestCount: 1), cancellationToken);
        var previousSearch = explorer.Loader.Loading;
        explorer.SearchText = "Door";
        await previousSearch.WaitAsync(cancellationToken);
        var rowsAfterCancellation = window.FindRows().Select(row => row.Name).ToArray();
        timeProvider.Advance(ExplorerViewModel.SearchDelay + desktop.Addin.Revit.Settings.Delay);
        desktop.Addin.Revit.Settings = new EmulatorSettings();
        await explorer.Loader.Loading.WaitAsync(cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(rowsAfterCancellation).Contains("Casework");
        await Assert.That(window.FindRows()).IsNotEmpty();
        await Assert.That(window.FindRows()).All(row => row.Name!.Contains("Door", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public async Task Search_EachCharacter_StartsOneSearchAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var explorer = window.Explorer;

        // Act
        explorer.SearchText = "Do";
        timeProvider.Advance(ExplorerViewModel.SearchDelay / 2);
        explorer.SearchText = "Doo";
        timeProvider.Advance(ExplorerViewModel.SearchDelay / 2);
        ConnectedDesktop.RunJobs();
        var isRunningBeforeDelay = !explorer.Loader.Loading.IsCompleted;
        var rowsBeforeDelay = window.FindRows().Select(row => row.Name).ToArray();
        timeProvider.Advance(ExplorerViewModel.SearchDelay / 2);
        await explorer.Loader.Loading.WaitAsync(cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(isRunningBeforeDelay).IsTrue();
        await Assert.That(rowsBeforeDelay).Contains("Casework");
        await Assert.That(window.FindRows()).All(row => row.Name!.Contains("Doo", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public async Task Search_UnknownName_ShowsEmptyStateThatClearsSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        await window.SearchAsync("Unknown name", cancellationToken);
        var headers = window.FindVisible<EmptyState>().Select(emptyState => emptyState.Header).ToArray();
        window.Explorer.CloseSearchCommand.Execute(null);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(headers).Contains("No objects found");
        await Assert.That(window.Explorer.SearchText).IsEmpty();
        await Assert.That(window.FindRow("Casework").IsLoaded).IsTrue();
    }

    [Test]
    public async Task Search_Path_OpensValueAtPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0];

        // Act
        await window.SearchAsync($"{wall.Id}.WallType", cancellationToken);
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.ObjectPath.SelectedObjects.Single().Name).IsEqualTo(wall.Name);
        await Assert.That(window.Explorer.ObjectPath.SelectedObjects.Single().Type).EndsWith("WallType");
    }

    [Test]
    public async Task Search_NameAfterPathWithoutValue_RemovesMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.SearchAsync($"{desktop.Walls[0].Id}.WallType.Missing", cancellationToken);
        var message = window.Explorer.Runner.ErrorMessage;

        // Act
        window.Explorer.SearchText = "Wall";
        await window.Explorer.Loader.WaitAsync().WaitAsync(cancellationToken);

        // Assert
        await Assert.That(message).IsNotNull();
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Follow_SelectionInRevit_OpensSelectedElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Materials"), cancellationToken);
        var rows = window.FindRow("Materials").Children[80..82];
        var elements = rows.Select(desktop.FindElement).ToArray();

        // Act
        desktop.Addin.Selection.Select(elements);
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count == 2, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 2, cancellationToken);
        desktop.Addin.Selection.Select([]);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(elements.Select(element => (long?)element.Id));
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo(rows);
        await Assert.That(window.FindRows()).Contains(rows[0]);
    }

    [Test]
    public async Task Follow_DisabledButton_PreservesObjectUntilButtonIsEnabled(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls");
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);
        var session = desktop.GetService<RevitSession>();
        var followButton = window.FindVisible<ToggleButton>().Single(button => ToolTip.GetTip(button) is "Follow the selection in the document");

        // Act
        followButton.IsChecked = false;
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() => session.GetSelection(window.ViewModel.Document.Id!).Count > 0, cancellationToken);
        var elementIdsWithoutFollowing = window.SelectedElementIds.ToArray();
        followButton.IsChecked = true;
        await window.Explorer.SelectionTracker.OpenSelectionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(elementIdsWithoutFollowing).IsEquivalentTo(new long?[] { walls[0].Id });
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { walls[1].Id });
    }

    [Test]
    public async Task SelectInRevit_SelectedRow_SelectsElementInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Materials"), cancellationToken);
        var row = window.FindRow("Materials").Children[1];
        await window.SelectAsync(row, cancellationToken);

        // Act
        window.Press(PhysicalKey.F6);
        await window.Explorer.SelectInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);
        window.Press(PhysicalKey.F7);
        await window.Explorer.ShowInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.Addin.Selection.SelectedElements).IsEquivalentTo([desktop.FindElement(row)]);
        await Assert.That(desktop.Requests!.Count("selection/show")).IsEqualTo(1);
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task SelectInRevit_SelectedGroup_PreservesSelectionInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        window.Explorer.SelectionTracker.IsFollowing = false;
        desktop.Addin.Selection.Select([wall]);
        await window.SelectAsync(window.FindRow("Materials"), cancellationToken);

        // Act
        window.Press(PhysicalKey.F6);
        await window.Explorer.SelectInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.Addin.Selection.SelectedElements).IsEquivalentTo([wall]);
    }

    [Test]
    public async Task IsWaiting_DialogLongerThanTimeLimit_LoadsRowsAfterDialog(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Explorer.Tree.Toggle(window.FindRow("Materials"));
        await desktop.ReportWaitAsync(cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(infoBar => infoBar.Title).ToArray();

        // Act
        timeProvider.Advance(TimeSpan.FromSeconds(30));
        await window.WaitAsync(() => window.FindVisible<Skeleton>().Any(), cancellationToken);
        var isWaitingAfterTimeLimit = window.Explorer.IsWaiting;
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
        await Assert.That(isWaitingAfterTimeLimit).IsTrue();
        await Assert.That(window.Explorer.IsWaiting).IsFalse();
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
        await Assert.That(window.FindRow("Materials").Children[0].IsLoaded).IsTrue();
    }

    [Test]
    public async Task HasDocument_DocumentClosesAndOpens_ShowsMessageAndThenTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await window.WaitAsync(() => !window.Explorer.HasDocument, cancellationToken);
        var headers = window.FindVisible<EmptyState>().Select(emptyState => emptyState.Header).ToArray();
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects.Count == 0, cancellationToken);
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(headers).IsEquivalentTo(new string?[] { "No open document" });
        await Assert.That(window.FindRow("Casework").IsLoaded).IsTrue();
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task HasDocument_SecondDocumentOpensAndCloses_ShowsNoEmptyTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.SelectAsync(window.FindRow("Floor Plan: Level 1"), cancellationToken);
        var names = window.FindRows().Select(row => row.Name).ToArray();
        var emptyStates = new List<string?>();

        // Act
        var project = desktop.Addin.Revit.OpenDocument(ModelSize.Empty);
        await WaitForDocumentsAsync(2);
        desktop.Addin.Revit.CloseDocument(project);
        await WaitForDocumentsAsync(1);

        // Assert
        await Assert.That(emptyStates).IsEmpty();
        await Assert.That(window.FindRows().Select(row => row.Name)).IsEquivalentTo(names, CollectionOrdering.Matching);
        await Assert.That(window.Explorer.Tree.SelectedRows.Single().Name).IsEqualTo("Floor Plan: Level 1");

        Task WaitForDocumentsAsync(int count)
        {
            return window.WaitAsync(() =>
            {
                emptyStates.AddRange(window.FindRows().Take(names.Length - 1).Where(row => !row.IsLoaded).Select(row => row.Name));

                if (window.FindRows().Count < names.Length - 1 || window.Explorer.Tree.SelectedRows.Count != 1)
                {
                    emptyStates.Add($"{window.FindRows().Count} rows, {window.Explorer.Tree.SelectedRows.Count} selected");
                }

                return window.Explorer.Tree.Root.Children.Length == count && window.Explorer.Loader.Loading.IsCompleted;
            }, cancellationToken);
        }
    }

    [Test]
    public async Task Grouping_OpenElement_ShowsNoEmptyTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[1]);
        await window.WaitForRowsAsync(cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 1, cancellationToken);
        var selectionCounts = new HashSet<int>();
        var unreadCounts = new HashSet<int>();

        // Act
        window.Explorer.Grouping = TreeGrouping.Class;
        await window.WaitAsync(() =>
        {
            selectionCounts.Add(window.Explorer.Tree.SelectedRows.Count);
            unreadCounts.Add(window.FindRows() is { Count: > 0 } rows ? rows.Count(row => !row.IsLoaded) : -1);

            return window.Explorer.Loader.Loading.IsCompleted;
        }, cancellationToken);

        // Assert
        await Assert.That(selectionCounts).IsEquivalentTo([1]);
        await Assert.That(unreadCounts).IsEquivalentTo([0]);
        await Assert.That(window.Explorer.Tree.SelectedRows.Single().Parent!.Name).IsEqualTo("Level");
    }

    [Test]
    public async Task Grouping_RevitWithoutResponse_ClearsTreeAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Explorer.Grouping = TreeGrouping.Class;
        ConnectedDesktop.RunJobs();
        timeProvider.Advance(ContentDelays.Replacement - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.RunJobs();
        var isLoadedBeforeDelay = window.Explorer.Tree.HasFirstLevel;
        timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => !window.Explorer.Tree.HasFirstLevel, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(isLoadedBeforeDelay).IsTrue();
        await Assert.That(window.FindRows().Select(row => row.Name)).Contains("Grid");
    }

    [Test]
    public async Task ShowSection_ClosedDocument_ShowsApplicationWithItsEntryPoints(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var button = window.FindVisible<Button>().Single(button => button.Content is "Show Application");

        // Act
        button.Command!.Execute(button.CommandParameter);
        await window.WaitAsync(() => window.FindRows().Count > 2, cancellationToken);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Application);
        await Assert.That(window.Explorer.Tree.Root.Children).HasSingleItem();
        await Assert.That(window.FindRows()[0].Name).IsEqualTo("Autodesk Revit 2027");
        await Assert.That(window.FindRow("Commands").Parent).IsEqualTo(window.FindRows()[0]);
        await Assert.That(window.FindVisible<Segmented>()).IsEmpty();
    }

    [Test]
    public async Task Search_NameOfElementInRevit_ShowsNoObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await window.SearchAsync("Toilet", cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.Root.Children).IsEmpty();
        await Assert.That(window.Explorer.Loader.HasNoMatches).IsTrue();
    }

    [Test]
    public async Task Search_RibbonButton_SelectsItsRowOnlyInSectionApplication(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.SearchAsync("Dormer", cancellationToken);
        var hasMatchInModel = !window.Explorer.Loader.HasNoMatches;
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await window.SearchAsync("Dormer", cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.SelectAsync(window.FindRow("Dormer"), cancellationToken);
        window.Explorer.CloseSearchCommand.Execute(null);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        var row = window.Explorer.Tree.SelectedRows.Single();

        using (Assert.Multiple())
        {
            await Assert.That(hasMatchInModel).IsFalse();
            await Assert.That(window.Explorer.ObjectPath.SelectedObjects.Single().Element).IsNull();
            await Assert.That((row.Parent!.Parent!.Name, row.Parent.Name, row.Name)).IsEqualTo(("Architecture", "Opening", "Dormer"));
        }
    }

    [Test]
    public async Task Search_ManyMatches_LoadsOnlyVisiblePages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var root = window.Explorer.Tree.Root;

        // Act
        await window.SearchAsync("Glazed", cancellationToken);
        var loadedCount = root.Children.Count(row => row.IsLoaded);
        window.FindVisible<TreeDataGrid>().Single().RowsPresenter!.BringIntoView(root.Children.Length - 1);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(root.Children.Length).IsGreaterThan(5 * ExplorerReader.PageSize);
        await Assert.That(loadedCount).IsEqualTo(ExplorerReader.PageSize);
        await Assert.That(root.Children[^1].IsLoaded).IsTrue();
        await Assert.That(root.Children.Count(row => row.IsLoaded)).IsLessThanOrEqualTo(3 * ExplorerReader.PageSize);
    }

    [Test]
    public async Task Search_TypedLetterInTree_OpensSearchThatReturnsFocus(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        window.Click(window.FindRow("Casework"));

        // Act
        window.KeyTextInput("w");
        window.KeyTextInput("a");
        var text = window.Explorer.SearchText;
        var isSearchFocused = window.FocusManager.GetFocusedElement() is TreeSearchBox;
        window.Press(PhysicalKey.Escape);

        // Assert
        await Assert.That(text).IsEqualTo("wa");
        await Assert.That(isSearchFocused).IsTrue();
        await Assert.That(window.Explorer.IsSearchOpen).IsFalse();
        await Assert.That(window.FocusManager.GetFocusedElement()).IsAssignableTo<TreeDataGridCell>();
    }

    [Test]
    public async Task Copy_ElementAndGroup_CopiesIdAndName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Materials"), cancellationToken);
        var row = window.FindRow("Materials").Children[0];
        window.Click(row, RawInputModifiers.Control);

        // Act
        window.Press(PhysicalKey.C, RawInputModifiers.Control);
        await window.WaitAsync(() => window.Clipboard!.TryGetTextAsync().Result is not null, cancellationToken);

        // Assert
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo($"Materials{Environment.NewLine}{desktop.FindElement(row).Id}");
    }

    [Test]
    public async Task OpenNewWindow_SelectedElement_OpensSameElementWithoutFollowing(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Materials"), cancellationToken);
        await window.SelectAsync(window.FindRow("Materials").Children[2], cancellationToken);

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var newWindow = desktop.Windows[1];
        await newWindow.WaitAsync(() => newWindow.Explorer.Tree.SelectedRows.Count > 0, cancellationToken);

        // Assert
        await Assert.That(newWindow.SelectedElementIds).IsEquivalentTo(window.SelectedElementIds);
        await Assert.That(newWindow.Explorer.SelectionTracker.IsFollowing).IsFalse();
        await Assert.That(newWindow.Explorer.Tree.SelectedRows.Single().Name).IsEqualTo(window.Explorer.Tree.SelectedRows.Single().Name);
    }

    [Test]
    public async Task Refresh_DeletedElement_RemovesRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Materials");
        await window.ExpandAsync(branch, cancellationToken);
        await window.SelectAsync(branch.Children[1], cancellationToken);
        await window.SelectAsync(branch.Children[2], cancellationToken, RawInputModifiers.Control);
        var count = branch.Children.Length;
        var elements = branch.Children[1..3].Select(desktop.FindElement).ToArray();
        ModelCommands.Delete(desktop.Addin.Revit, [elements[0]]);

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => branch.Children.Length == count - 1 && window.SelectedElementIds.Count() is 1, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(window.FindRows().Select(row => row.Description)).DoesNotContain(elements[0].Description);
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { elements[1].Id });
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task DoubleClick_Branch_ExpandsAndCollapsesIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Casework");
        var collapsedRows = window.FindRows();

        // Act
        window.Click(branch, count: 2);
        await window.WaitForRowsAsync(cancellationToken);
        var expandedRows = window.FindRows();
        window.Explorer.Tree.Toggle(branch);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(expandedRows).Contains(branch.Children[0]);
        await Assert.That(window.FindRows()).IsEquivalentTo(collapsedRows);
    }

    private static int CountTreeRequests(ConnectedDesktop desktop)
    {
        return new[] { "tree/getRoots", "tree/getChildren" }.Sum(desktop.Requests!.Count);
    }
}
