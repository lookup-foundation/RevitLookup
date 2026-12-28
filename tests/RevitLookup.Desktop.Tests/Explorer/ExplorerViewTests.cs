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
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ExplorerViewTests
{
    [Test]
    public async Task Search_NameOfWallType_ShowsOnlyObjectsWithName(CancellationToken cancellationToken)
    {
        // Arrange
        const string name = "Exterior - Brick on CMU";
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Document!;
        var expectedCount = document.Elements.Concat(document.ElementTypes).Count(element => element.Name == name);

        // Act
        await window.SearchAsync(name, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.Root.Children).Count().IsEqualTo(expectedCount);
        await Assert.That(window.FindRows()).All(row => row.Name == name);
    }

    [Test]
    public async Task Start_LargeModel_ShowsFirstLevelWithinSecond(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Large);
        var elementCount = desktop.Addin.Revit.Session.Document!.Elements.Count();
        var startTimestamp = TimeProvider.System.GetTimestamp();

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var duration = TimeProvider.System.GetElapsedTime(startTimestamp);

        // Assert
        await Assert.That(elementCount).IsGreaterThanOrEqualTo(300_000);
        await Assert.That(window.Explorer.Tree.Root.Children).All(row => row.IsLoaded);
        await Assert.That(duration).IsLessThan(TimeSpan.FromSeconds(1));
    }

    [Test]
    public async Task IsWindowVisible_ClosedWindow_RequestsSelectionAfterItOpensAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.Document!.GetElements("Walls");
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count > 0, cancellationToken);
        var session = desktop.GetService<RevitSession>();

        // Act
        window.Close();
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() => session.SelectedObjectIds.Count > 0, cancellationToken);
        var elementIdsWhileHidden = window.SelectedElementIds.ToArray();
        await desktop.RequestWindowAsync(cancellationToken);
        await window.Explorer.FollowCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(elementIdsWhileHidden).IsEquivalentTo(new long?[] { walls[0].Id });
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { walls[1].Id });
    }

    [Test]
    public async Task IsWindowVisible_CommandOfRevitOpensClosedWindow_ShowsObjectOfCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.Document!.GetElements("Walls");
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var session = desktop.GetService<RevitSession>();
        window.Close();
        desktop.Addin.Selection.Select([walls[0]]);
        await window.WaitAsync(() => session.SelectedObjectIds.Count > 0, cancellationToken);

        // Act
        await desktop.RequestWindowAsync(cancellationToken, walls[1]);
        await window.Explorer.OpenCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { walls[1].Id });
    }

    [Test]
    public async Task Grouping_SeveralSelectedElements_SelectsSameElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Casework"), cancellationToken);
        var branch = window.FindRow("Casework");
        await window.SelectAsync(branch.Children[0], cancellationToken);
        await window.SelectAsync(branch.Children[2], cancellationToken, RawInputModifiers.Control);
        var elementIds = window.SelectedElementIds.ToArray();

        // Act
        window.FindVisible<Segmented>().Single().SelectedIndex = (int)TreeGrouping.Class;
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var elementIdsAfterChange = window.SelectedElementIds.ToArray();
        window.Explorer.Tree.Toggle(window.FindRow("FamilyInstance"));
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count > 0, cancellationToken);

        // Assert
        await Assert.That(elementIds).Count().IsEqualTo(2);
        await Assert.That(elementIdsAfterChange).IsEquivalentTo(elementIds);
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(elementIds);
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(row => row.Object?.Element?.ElementId)).IsEquivalentTo(elementIds);
    }

    [Test]
    public async Task Pick_EscapeInRevit_ShowsPreviousObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.Document!.GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count > 0, cancellationToken);

        // Act
        window.Explorer.PickCommand.Execute(PickKind.Face);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is PickKind.Face, cancellationToken);
        var prompts = window.FindVisible<TextBlock>().Select(textBlock => textBlock.Text).ToArray();
        desktop.Addin.Selection.CompletePick(isCanceled: true);
        await window.Explorer.PickCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(prompts).Contains("Pick a face in Revit");
        await Assert.That(window.Explorer.ActivePick).IsNull();
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { wall.Id });
    }

    [Test]
    public async Task Pick_ObjectInRevit_OpensObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Explorer.PickCommand.Execute(PickKind.Face);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);
        var isWaiting = window.Explorer.IsWaiting;
        desktop.Addin.Selection.CompletePick(isCanceled: false);
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        await Assert.That(isWaiting).IsFalse();
        await Assert.That(window.Explorer.SelectedObjects.Single().Type).EndsWith("Face");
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
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is null, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.ActivePick).IsNull();
        await Assert.That(window.Explorer.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Search_ColumnOfSpreadsheet_FindsEachElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Document!;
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
        desktop.Addin.Revit.Delay = ResponseDelay.Long;

        // Act
        explorer.SearchText = "Wall";
        timeProvider.Advance(ExplorerViewModel.SearchDelay);
        ConnectedDesktop.Settle();
        var previousSearch = explorer.LoadCommand.ExecutionTask!;
        explorer.SearchText = "Door";
        await previousSearch.WaitAsync(cancellationToken);
        var rowsAfterCancellation = window.FindRows().Select(row => row.Name).ToArray();
        desktop.Addin.Revit.Delay = ResponseDelay.None;
        timeProvider.Advance(ExplorerViewModel.SearchDelay);
        await explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();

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
        ConnectedDesktop.Settle();
        var isRunningBeforeDelay = explorer.LoadCommand.IsRunning;
        var rowsBeforeDelay = window.FindRows().Select(row => row.Name).ToArray();
        timeProvider.Advance(ExplorerViewModel.SearchDelay / 2);
        await explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();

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
        var wall = desktop.Addin.Revit.Session.Document!.GetElements("Walls")[0];

        // Act
        await window.SearchAsync($"{wall.Id}.WallType", cancellationToken);
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.SelectedObjects.Single().Name).IsEqualTo(wall.Name);
        await Assert.That(window.Explorer.SelectedObjects.Single().Type).EndsWith("WallType");
    }

    [Test]
    public async Task Follow_SelectionInRevit_OpensSelectedElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Casework"), cancellationToken);
        var elements = desktop.Addin.Revit.Session.Document!.GetElements("Casework").Skip(80).Take(2).ToArray();

        // Act
        desktop.Addin.Selection.Select(elements);
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count == 2, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 2, cancellationToken);
        desktop.Addin.Selection.Select([]);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(elements.Select(element => (long?)element.Id));
        await Assert.That(window.FindRows()).Contains(window.Explorer.Tree.SelectedRows[0]);
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(row => row.Description)).IsEquivalentTo(elements.Select(string? (element) => element.Description));
    }

    [Test]
    public async Task Follow_DisabledButton_PreservesObjectUntilButtonIsEnabled(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Addin.Revit.Session.Document!.GetElements("Walls");
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count > 0, cancellationToken);
        var session = desktop.GetService<RevitSession>();
        var followButton = window.FindVisible<ToggleButton>().Single(button => ToolTip.GetTip(button) is "Follow the selection of Revit");

        // Act
        followButton.IsChecked = false;
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() => session.SelectedObjectIds.Count > 0, cancellationToken);
        var elementIdsWithoutFollowing = window.SelectedElementIds.ToArray();
        followButton.IsChecked = true;
        await window.Explorer.FollowCommand.ExecutionTask!.WaitAsync(cancellationToken);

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
        await window.ExpandAsync(window.FindRow("Casework"), cancellationToken);
        await window.SelectAsync(window.FindRow("Casework").Children[1], cancellationToken);

        // Act
        window.Press(PhysicalKey.F6);
        await window.Explorer.SelectInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);
        window.Press(PhysicalKey.F7);
        await window.Explorer.ShowInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.Addin.Selection.SelectedElements).IsEquivalentTo([desktop.Addin.Revit.Session.Document!.GetElements("Casework")[1]]);
        await Assert.That(window.Explorer.ErrorMessage).IsNull();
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
        window.Explorer.Tree.Toggle(window.FindRow("Casework"));
        await window.WaitAsync(() => window.Explorer.IsWaiting, cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(infoBar => infoBar.Title).ToArray();

        // Act
        timeProvider.Advance(RequestQueue.TimeLimit);
        await window.WaitAsync(() => window.FindVisible<Skeleton>().Any(), cancellationToken);
        var isWaitingAfterTimeLimit = window.Explorer.IsWaiting;
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
        await Assert.That(isWaitingAfterTimeLimit).IsTrue();
        await Assert.That(window.Explorer.IsWaiting).IsFalse();
        await Assert.That(window.Explorer.ErrorMessage).IsNull();
        await Assert.That(window.FindRow("Casework").Children[0].IsLoaded).IsTrue();
    }

    [Test]
    public async Task HasDocument_DocumentClosesAndOpens_ShowsMessageAndThenTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Addin.Revit.Session.Document!.GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        desktop.Addin.Revit.IsDocumentOpen = false;
        await window.WaitAsync(() => !window.Explorer.HasDocument, cancellationToken);
        var headers = window.FindVisible<EmptyState>().Select(emptyState => emptyState.Header).ToArray();
        var islandCount = window.FindIslands().Count;
        await window.WaitAsync(() => window.Explorer.SelectedObjects.Count == 0, cancellationToken);
        desktop.Addin.Revit.IsDocumentOpen = true;
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(headers).IsEquivalentTo(new string?[] { "No open document" });
        await Assert.That(islandCount).IsEqualTo(1);
        await Assert.That(window.FindRow("Casework").IsLoaded).IsTrue();
        await Assert.That(window.Explorer.ErrorMessage).IsNull();
    }

    [Test]
    public async Task ShowSection_ClosedDocument_ShowsApplicationWithItsEntryPoints(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.IsDocumentOpen = false);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var button = window.FindVisible<Button>().Single(button => button.Content is "Show the Application");

        // Act
        button.Command!.Execute(button.CommandParameter);
        await window.WaitAsync(() => window.FindRows().Count > 2, cancellationToken);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Revit);
        await Assert.That(window.Explorer.Tree.Root.Children).HasSingleItem();
        await Assert.That(window.FindRows().Select(row => row.Name)).IsEquivalentTo(new string?[] { "Autodesk Revit 2027", "Application", "UIApplication", "Ribbon", "Commands", "Performance adviser", "Updaters", "Schemas", "External services" });
        await Assert.That(window.FindVisible<Segmented>()).IsEmpty();
    }

    [Test]
    public async Task Search_NameOfCommandInRevit_ShowsNoElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Revit);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await window.SearchAsync("Wall", cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.Root.Children).IsEmpty();
        await Assert.That(window.Explorer.HasNoMatches).IsTrue();
    }

    [Test]
    public async Task Expand_LongBranch_LoadsOnlyVisiblePages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Curtain Panels");

        // Act
        await window.ExpandAsync(branch, cancellationToken);
        var loadedCount = branch.Children.Count(row => row.IsLoaded);
        window.Press(PhysicalKey.End);
        window.FindVisible<TreeDataGrid>().Single().RowsPresenter!.BringIntoView(branch.Children.Length);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(branch.Children.Length).IsEqualTo(desktop.Addin.Revit.Session.Document!.GetElements("Curtain Panels").Count);
        await Assert.That(loadedCount).IsEqualTo(ExplorerReader.PageSize);
        await Assert.That(branch.Children[^1].IsLoaded).IsTrue();
        await Assert.That(branch.Children.Count(row => row.IsLoaded)).IsLessThanOrEqualTo(3 * ExplorerReader.PageSize);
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
        var isSearchFocused = window.FocusManager!.GetFocusedElement() is ExplorerSearchBox;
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
        await window.ExpandAsync(window.FindRow("Casework"), cancellationToken);
        window.Click(window.FindRow("Casework").Children[0], RawInputModifiers.Control);

        // Act
        window.Press(PhysicalKey.C, RawInputModifiers.Control);
        await window.WaitAsync(() => window.Clipboard!.TryGetTextAsync().Result is not null, cancellationToken);

        // Assert
        var element = desktop.Addin.Revit.Session.Document!.GetElements("Casework")[0];
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo($"Casework{Environment.NewLine}{element.Id}");
    }

    [Test]
    public async Task OpenNewWindow_SelectedElement_OpensSameElementWithoutFollowing(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Casework"), cancellationToken);
        await window.SelectAsync(window.FindRow("Casework").Children[2], cancellationToken);

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var newWindow = desktop.Windows[1];
        await newWindow.WaitAsync(() => newWindow.Explorer.Tree.SelectedRows.Count > 0, cancellationToken);

        // Assert
        await Assert.That(newWindow.SelectedElementIds).IsEquivalentTo(window.SelectedElementIds);
        await Assert.That(newWindow.Explorer.IsFollowing).IsFalse();
        await Assert.That(newWindow.Explorer.Tree.SelectedRows.Single().Name).IsEqualTo(window.Explorer.Tree.SelectedRows.Single().Name);
    }

    [Test]
    public async Task Refresh_DeletedElement_RemovesRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Casework");
        await window.ExpandAsync(branch, cancellationToken);
        await window.SelectAsync(branch.Children[1], cancellationToken);
        await window.SelectAsync(branch.Children[2], cancellationToken, RawInputModifiers.Control);
        var document = desktop.Addin.Revit.Session.Document!;
        var count = branch.Children.Length;
        var elements = document.GetElements("Casework").Skip(1).Take(2).ToArray();
        desktop.Addin.Revit.Commit(() => new ModelTransaction { Name = "Delete", DeletedElements = document.Delete([elements[0]]) });

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => branch.Children.Length == count - 1, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(window.FindRows().Select(row => row.Description)).DoesNotContain(elements[0].Description);
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { elements[1].Id });
        await Assert.That(window.Explorer.ErrorMessage).IsNull();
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
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(expandedRows).Contains(branch.Children[0]);
        await Assert.That(window.FindRows()).IsEquivalentTo(collapsedRows);
    }
}
