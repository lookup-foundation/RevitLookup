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
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using TreeDataGrid.Controls.A.Primitives;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections.Workspace;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class WorkspaceViewTests
{
    [Test]
    public async Task Select_RowOfTree_ShowsItsMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);

        // Act
        window.Click(rows[1]);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo($"Level {rows[1].Description}");
        await Assert.That(window.GetMember("Name").Text).IsEqualTo(rows[1].Name);
    }

    [Test]
    public async Task Select_SeveralRows_ComparesObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);

        // Act
        window.Click(rows[0]);
        window.Click(rows[2], RawInputModifiers.Shift);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo("3 objects");
        await Assert.That(window.Inspector.ObjectIds).IsEquivalentTo(rows[..3].Select(row => row.Content!.ObjectId!));
    }

    [Test]
    public async Task Select_Group_ComparesItsObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var casework = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Casework");
        var siblings = casework.Where(element => element.Name == casework[0].Name).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, casework[0]);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 1, cancellationToken);

        // Act
        window.Click(window.Explorer.Tree.SelectedRows[0].Parent!);
        await window.WaitForSetAsync(siblings.Length, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo($"{casework[0].Name} ({siblings.Length})");
        await Assert.That(Enumerable.Range(0, siblings.Length).Select(index => window.Comparison.Comparison.GetObject(index)!.Element!.ElementId)).IsEquivalentTo(siblings.Select(element => element.Id));
    }

    [Test]
    public async Task Select_RowsInQuickSuccession_ShowsOnlyLastObject(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);
        var steps = new List<InspectorStep>();
        await desktop.ChangeDelayAsync(TimeSpan.FromSeconds(1), cancellationToken);

        // Act
        foreach (var row in rows[..4])
        {
            window.Click(row);
            steps.Add(window.Inspector.RequestedPath[^1]);
        }

        desktop.Addin.Revit.Settings = new EmulatorSettings();
        await window.WaitAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromSeconds(1));

            return window.Members is { Count: > 0 } members && members.All(member => !member.IsUnread) && window.OpenedObject is not null;
        }, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Single()).IsEqualTo(steps[^1]);
        await Assert.That(window.OpenedObject!.Name).IsEqualTo(rows[3].Name);
        await Assert.That(steps[..^1]).All(step => step.Rows.OfType<MemberRow>().All(member => member.Text is null)).Because("the next selection cancels the reading");
    }

    [Test]
    public async Task Follow_SelectionOfRevit_OpensObjectOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetWalls(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var changeCount = 0;
        window.Inspector.PropertyChanged += (_, eventArgs) => changeCount += eventArgs.PropertyName is nameof(InspectorViewModel.CurrentStep) ? 1 : 0;

        // Act
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([walls[1].Id]), cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        await window.Explorer.SelectionTracker.OpenSelectionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(changeCount).IsEqualTo(1);
        await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo($"Wall {walls[1].Id}");
    }

    [Test]
    public async Task SelectInRevit_OpenValue_PreservesPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await OpenValueAsync(window, "LevelId", cancellationToken);
        var step = window.Inspector.CurrentStep;

        // Act
        window.Press(PhysicalKey.F6);
        await window.WaitAsync(() => window.Explorer.SelectionTracker.OpenSelectionTask is { IsCompleted: true }, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep).IsEqualTo(step);
        await Assert.That(window.Inspector.HasPath).IsTrue();
    }

    [Test]
    public async Task SelectInRevit_RowOfList_PreservesListUntilNextSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = GetWalls(desktop);
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.ShowMemberAsync("LevelId", cancellationToken);
        var step = window.Inspector.CurrentStep!;

        // Act
        window.Press(PhysicalKey.F6);
        await window.WaitAsync(() => window.Explorer.SelectionTracker.OpenSelectionTask is { IsCompleted: true }, cancellationToken);
        var stepAfterRequest = window.Inspector.CurrentStep;
        var selectedRow = step.SelectedRow;
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([walls[1].Id]), cancellationToken);
        desktop.Addin.Selection.Select([walls[0].FindLevel()!]);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([walls[0].FindLevel()!.Id]), cancellationToken);

        // Assert
        await Assert.That(stepAfterRequest).IsSameReferenceAs(step);
        await Assert.That(selectedRow).IsNotNull();
        await Assert.That(window.Inspector.HasPath).IsFalse();
    }

    [Test]
    public async Task SelectInRevit_CurveOfEdge_PreservesListForNextCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);
        var edge = await desktop.GetService<ObjectReader>().OpenAsync($"{wall.Id}.Geometry[0][0].Edges[0]", documentId: null, cancellationToken);
        window.Inspector.Open([edge.ObjectId]);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { InspectedObject.Type: "Autodesk.Revit.DB.Edge" } }, cancellationToken);
        await window.ShowMemberAsync("AsCurve()", cancellationToken);
        var step = window.Inspector.CurrentStep!;
        var row = step.SelectedRow;

        // Act
        window.Press(PhysicalKey.F6);
        await window.WaitAsync(() => window.Explorer.SelectionTracker.OpenSelectionTask is { IsCompleted: true }, cancellationToken);
        var stepAfterSelection = window.Inspector.CurrentStep;
        window.Press(PhysicalKey.F7);
        await window.WaitAsync(() => desktop.Requests!.Count("selection/show") == 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(row).IsNotNull();
            await Assert.That(stepAfterSelection).IsSameReferenceAs(step);
            await Assert.That(step.SelectedRow).IsSameReferenceAs(row);
        }
    }

    [Test]
    public async Task IsFollowing_EnabledAfterRequest_OpensSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);
        await window.ShowMemberAsync("LevelId", cancellationToken);
        window.Explorer.SelectionTracker.IsFollowing = false;
        window.Press(PhysicalKey.F6);
        await window.WaitAsync(() => desktop.Addin.Selection.SelectedElements.Count == 1 && desktop.GetService<RevitSession>().GetSelection(window.ViewModel.Document.Id!).Count == 1, cancellationToken);

        // Act
        window.Explorer.SelectionTracker.IsFollowing = true;

        // Assert
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([wall.FindLevel()!.Id]), cancellationToken);
    }

    [Test]
    public async Task Open_ValueInLoadedBranch_SelectsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);
        await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);
        var wallRows = window.Explorer.Tree.SelectedRows;

        // Act
        await OpenValueAsync(window, "LevelId", cancellationToken);
        await window.Explorer.Navigator.Change.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(wallRows.Single().Object!.Element!.ElementId).IsEqualTo(wall.Id);
        await Assert.That(window.Explorer.Tree.SelectedRows.Single()).IsEqualTo(rows.Single(row => row.Name == wall.FindLevel()!.Name));
        await Assert.That(window.Inspector.Path).Count().IsEqualTo(2);
    }

    [Test]
    public async Task Open_ValueWithoutRow_PreservesSelectedRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);
        window.Click(rows[1]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await OpenValueAsync(window, "Category", cancellationToken);
        await window.Explorer.Navigator.Change.WaitAsync(cancellationToken);
        var valueRows = window.Explorer.Tree.SelectedRows;
        FocusPart(window, SectionPart.Content);
        window.Press(PhysicalKey.Backspace);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(valueRows).IsEquivalentTo([rows[1]]);
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([rows[1]]);
        await Assert.That(window.OpenedObject!.Name).IsEqualTo(rows[1].Name);
    }

    [Test]
    [Arguments(SectionPart.Content)]
    [Arguments(SectionPart.LeftPane)]
    public async Task Press_F5_ReadsHalfWithFocusOnce(SectionPart part, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);
        window.Click(rows[1]);
        await window.WaitForMembersAsync(cancellationToken);
        FocusPart(window, part);

        var treeReadings = new HashSet<TreeRow?> { rows[1].Content };
        var listReadings = new HashSet<string>();
        rows[1].PropertyChanged += (_, _) => treeReadings.Add(rows[1].Content);
        var member = window.GetMember("Document");
        member.PropertyChanged += (_, _) => listReadings.Add(member.Member.Value!.ObjectId!);

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitForRowsAsync(cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        await window.WaitAsync(() => part is SectionPart.Content || treeReadings.Count > 1, cancellationToken);

        // Assert
        await Assert.That((treeReadings.Count - 1, listReadings.Count)).IsEqualTo(part is SectionPart.LeftPane ? (1, 0) : (0, 1));
    }

    [Test]
    public async Task Press_Escape_CancelsOneOperationOfHalfWithFocus(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Explorer.PickCommand.Execute(PickKind.Edge);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);
        FocusPart(window, SectionPart.Content);
        window.Press(PhysicalKey.F5);

        // Act
        window.Press(PhysicalKey.Escape);
        var canCancelList = window.Inspector.CanCancel;
        var pickAfterFirstKey = window.Explorer.SelectionTracker.ActivePick;
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is null && window.Explorer.SelectionTracker.ActivePick is null, cancellationToken);

        // Assert
        await Assert.That(canCancelList).IsFalse();
        await Assert.That(pickAfterFirstKey).IsEqualTo(PickKind.Edge);
        await Assert.That(window.Explorer.SelectionTracker.ActivePick).IsNull();
    }

    [Test]
    public async Task Press_EscapeInTree_EndsPickBeforeReading(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Explorer.PickCommand.Execute(PickKind.Edge);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is not null, cancellationToken);
        FocusPart(window, SectionPart.Content);
        window.Press(PhysicalKey.F5);
        FocusPart(window, SectionPart.LeftPane);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Explorer.SelectionTracker.ActivePick).IsNull();
        await Assert.That(window.GetMember("WallType").Text).IsNotNull().Because("the list continues the reading");
    }

    [Test]
    public async Task Press_Backspace_ReturnsOnlyFromList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await OpenValueAsync(window, "LevelId", cancellationToken);

        // Act
        FocusPart(window, SectionPart.LeftPane);
        window.Press(PhysicalKey.Backspace);
        var hasPathAfterTree = window.Inspector.HasPath;
        window.Layout.FocusSearch();
        window.Press(PhysicalKey.Backspace);
        var hasPathAfterSearch = window.Inspector.HasPath;
        FocusPart(window, SectionPart.Content);
        window.Press(PhysicalKey.Backspace);

        // Assert
        await Assert.That(hasPathAfterTree).IsTrue();
        await Assert.That(hasPathAfterSearch).IsTrue();
        await Assert.That(window.Inspector.HasPath).IsFalse();
    }

    [Test]
    public async Task Press_LetterWithoutFocus_StartsSearchOfMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.FocusManager.Focus(null);

        // Act
        window.KeyTextInput("w");
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.SearchText).IsEqualTo("w");
        await Assert.That(window.Explorer.SearchText).IsEmpty();
    }

    [Test]
    public async Task IsWaiting_OpenDialog_ShowsOneMessageForBothHalves(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Explorer.RefreshCommand.Execute(null);
        window.Inspector.Refresh();
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Explorer.IsWaiting && window.Inspector.IsWaiting, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<InfoBar>().Select(infoBar => infoBar.Title)).IsEquivalentTo(new string?[] { "Waiting for Revit" });
    }

    [Test]
    public async Task ShowSection_Application_ShowsMembersOfItsOwnObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, GetWalls(desktop)[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);
        window.Click(window.FindRows()[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var typeInRevit = window.OpenedObject!.Type;
        window.Open(Section.Model);

        // Assert
        await Assert.That(typeInRevit).IsEqualTo("RevitLookup.Playground.Revit.Model.Inspection.RunningRevit");
        await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo($"Wall {GetWalls(desktop)[0].Id}");
    }

    [Test]
    public async Task Refresh_DeletedObjectInTree_ShowsReasonInList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = GetWalls(desktop)[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);
        ModelCommands.Delete(desktop.Addin.Revit, [wall]);

        // Act
        FocusPart(window, SectionPart.LeftPane);
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.CurrentStep!.Failure!.Title).IsEqualTo("The object is deleted");
    }

    [Test]
    public async Task Refresh_SeveralTimes_ReleasesObjectsOfPreviousRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var rows = await ExpandLevelsAsync(window, cancellationToken);
        window.Explorer.Tree.Toggle(window.FindRow("Levels"));
        await RefreshLevelsAsync();
        var count = openObjects.Count;

        // Act
        for (var refresh = 0; refresh < 3; refresh++)
        {
            await RefreshLevelsAsync();
        }

        // Assert
        await Assert.That(rows).All(row => row.IsLoaded);
        await Assert.That(openObjects.Count).IsEqualTo(count);

        async Task RefreshLevelsAsync()
        {
            await window.WaitForSetAsync(rows.Length, cancellationToken);
            var objectIds = window.Inspector.ObjectIds;
            await RefreshTreeAsync(window, cancellationToken);
            await window.WaitAsync(() => !ReferenceEquals(window.Inspector.ObjectIds, objectIds), cancellationToken);
            await window.WaitForSetAsync(rows.Length, cancellationToken);
        }
    }

    private static async Task RefreshTreeAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        window.Explorer.RefreshCommand.Execute(null);
        await window.Explorer.Loader.Loading.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
    }

    /// <summary>
    ///     Expands the branch of the levels, which is short enough for the window.
    /// </summary>
    private static async Task<ExplorerRow[]> ExpandLevelsAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Levels");
        await window.ExpandAsync(branch, cancellationToken);

        return [..branch.Children];
    }

    private static async Task OpenValueAsync(LookupWindow window, string name, CancellationToken cancellationToken)
    {
        window.GetMember(name).OpenCommand.Execute(null);
        ConnectedDesktop.RunJobs();
        await window.WaitForMembersAsync(cancellationToken);
    }

    private static void FocusPart(LookupWindow window, SectionPart part)
    {
        Control control = part is SectionPart.LeftPane ? window.FindVisible<TreeDataGridRow>().First() : window.RowList;
        control.Focusable = true;
        control.Focus();
        ConnectedDesktop.RunJobs();
    }

    private static IReadOnlyList<SampleElement> GetWalls(ConnectedDesktop desktop)
    {
        return desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls");
    }
}
