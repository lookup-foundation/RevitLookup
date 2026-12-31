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

using System.Globalization;
using Autodesk.Revit.DB;
using Avalonia.Controls;
using Avalonia.Input;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RowFinderTests
{
    private static readonly TimeSpan RequestDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan SlowMemberDuration = TimeSpan.FromHours(1);

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task Open_LastCurtainPanel_ReadsOnlyItsBranch(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var panel = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Curtain Panels")[^1];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Explorer.Grouping = grouping;
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var pageCount = desktop.Requests!.Count("tree/getChildren");

        // Act
        await desktop.RequestWindowAsync(cancellationToken, panel);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        var row = window.Explorer.Tree.SelectedRows.Single();

        using (Assert.Multiple())
        {
            await Assert.That(row.Object!.Element!.ElementId).IsEqualTo(panel.Id);
            await Assert.That(window.FindRows()).Contains(row);
            await Assert.That(desktop.Requests.Count("tree/getBranches")).IsEqualTo(1);
            await Assert.That(desktop.Requests.Count("tree/getChildren") - pageCount).IsLessThanOrEqualTo(GetLevel(row) + 1).Because("only the pages above the row and the page after it are visible");
        }
    }

    [Test]
    public async Task Open_Element_ReadsItsMembersOnceBeforeAndAfterItsDescription(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[3]);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows).HasSingleItem();
        await Assert.That(desktop.Requests!.Count("inspection/getMembers")).IsEqualTo(2).Because("the parameters appear in the list after Revit describes the element");
    }

    [Test]
    [Arguments(PickKind.Face, "PlanarFace")]
    [Arguments(PickKind.Edge, "Edge")]
    [Arguments(PickKind.Point, "95.21028111351706, 66.79715261384516, -0.8202099737532808")]
    public async Task Pick_PartOfWall_SelectsRowOfWall(PickKind kind, string name, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await PickAsync(desktop, window, kind, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        var row = window.Explorer.Tree.SelectedRows.Single();

        using (Assert.Multiple())
        {
            await Assert.That(row.Object!.Element!.ElementId).IsEqualTo(desktop.Walls[0].Id);
            await Assert.That(window.FindRows()).Contains(row);
            await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo([$"Wall {desktop.Walls[0].Id}", name], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Click_MarkedRowOfFace_OpensWall(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await PickAsync(desktop, window, PickKind.Face, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var row = window.Explorer.Tree.SelectedRows.Single();

        // Act
        await window.SelectAsync(row, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var pathOfWall = window.Inspector.Path;
        window.Click(row);

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
        await Assert.That(pathOfWall).HasSingleItem();
        await Assert.That(window.Inspector.RequestedPath).IsEqualTo(pathOfWall).Because("the wall is already open");
    }

    [Test]
    [Arguments("Views", 0, "Floor Plan: Level 1")]
    [Arguments("Views", 1, "Floor Plan: Level 2")]
    [Arguments("Schedules", 0, "Schedule: Room Finish Schedule")]
    public async Task Open_View_HasOneNameInWindow(string category, int index, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements(category)[index]);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Explorer.Tree.SelectedRows.Single().Name).IsEqualTo(expectedName);
            await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo(expectedName);
            await Assert.That(window.Inspector.Details.Content!.Title).IsEqualTo(expectedName);
        }
    }

    [Test]
    public async Task Open_Document_ShowsTitleOfActiveViewInValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, document);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(window.GetMember("ActiveView").Text).IsEqualTo($"Floor Plan: Level 1, ID{document.ActiveView.Id}");
    }

    [Test]
    public async Task Pick_LinkedElement_SelectsRowOfLink(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var link = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("RVT Links")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await PickAsync(desktop, window, PickKind.LinkedElement, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        var row = window.Explorer.Tree.SelectedRows.Single();
        var linkedWall = window.OpenedObject!;

        using (Assert.Multiple())
        {
            await Assert.That(row.Parent!.Name).IsEqualTo("RVT Links");
            await Assert.That(row.Object!.Element!.ElementId).IsEqualTo(link.Id).Because("the commands of the row concern the link");
            await Assert.That(linkedWall.Path).IsEqualTo($"{link.Id}.GetLinkDocument().{linkedWall.Element!.ElementId}");
            await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo([$"RevitLinkInstance {link.Id}", $"Wall {linkedWall.Element.ElementId}"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Paste_PathThroughLink_SelectsRowOfLinkAndOpensParameters(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        var link = document.GetElements("RVT Links")[0];
        var linkedWall = document.GetLinkedDocument(link).GetElements("Walls")[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[1]);
        await window.WaitForObjectAsync(cancellationToken);

        // Act
        await window.SearchAsync($"{link.Id}.GetLinkDocument().{linkedWall.Id}", cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var rowObjects = await window.Explorer.DescribeSelectionAsync();
        await window.OpenParametersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rowObjects.Select(static rowObject => rowObject.Element?.ElementId)).IsEquivalentTo(new long?[] { link.Id });
            await Assert.That((window.OpenedObject!.Element!.DocumentId, window.OpenedObject!.Element!.ElementId)).IsEqualTo((linkedWall.Document.Id, linkedWall.Id));
            await Assert.That(window.Members.Select(static member => member.Name)).Contains("Length");
        }
    }

    [Test]
    public async Task Open_ParametersOfElementInTree_ShowsThemWithValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var category = window.FindRow("Levels");
        await window.ExpandAsync(category, cancellationToken);
        var level = window.FindRows().First(row => row.Parent == category);

        // Act
        await window.SelectAsync(level, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        await window.OpenParametersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.OpenedObject!.Element!.ElementId.ToString(CultureInfo.InvariantCulture)).IsEqualTo(level.Description);
            await Assert.That(window.Inspector.CurrentStep!.Rows.OfType<GroupRow>().Select(static group => group.Name)).Contains("Identity Data");
            await Assert.That(window.GetMember("Category").Text).IsEqualTo("Levels");
        }
    }

    [Test]
    [Arguments(TreeGrouping.Category, "Walls")]
    [Arguments(TreeGrouping.Level, "Basement", "Walls")]
    [Arguments(TreeGrouping.Class, "WallType")]
    public async Task Open_ElementType_SelectsGroupOrRowOfType(TreeGrouping grouping, params string[] expectedParents)
    {
        // Arrange
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var wallType = desktop.Walls.First(static wall => wall.Level!.Name == "Basement").ElementType!;
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Explorer.Grouping = grouping;
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await desktop.RequestWindowAsync(cancellationToken, wallType);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        var row = window.Explorer.Tree.SelectedRows.Single();
        var parents = new Stack<string>();

        for (var parent = row.Parent!; parent.Parent!.Parent is not null; parent = parent.Parent)
        {
            parents.Push(parent.Name!);
        }

        using (Assert.Multiple())
        {
            await Assert.That(row.Name).IsEqualTo(wallType.Name);
            await Assert.That(parents).IsEquivalentTo(expectedParents, CollectionOrdering.Matching);
            await Assert.That(row.Object?.Element?.ElementId).IsEqualTo(grouping is TreeGrouping.Class ? wallType.Id : null).Because("the group contains the walls and has no commands of the type");
            await Assert.That(window.Inspector.Path).HasSingleItem();
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task Open_Document_SelectsRoot(int index, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        await desktop.OpenDocumentAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.Documents[index];

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, document);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.Root.Children).Count().IsEqualTo(2);
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([window.Explorer.Tree.Root.Children[index]]);
        await Assert.That(window.Explorer.Tree.SelectedRows[0].Name).IsEqualTo(document.Name);
    }

    [Test]
    public async Task Open_ElementsOfTwoDocuments_SelectsRowsInTheirDocuments(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        await desktop.OpenDocumentAsync(cancellationToken);
        var documents = desktop.Addin.Revit.Session.Documents;
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var roots = new List<ExplorerRow>();

        // Act
        foreach (var document in documents)
        {
            await desktop.RequestWindowAsync(cancellationToken, document.GetElements("Levels")[0]);
            await window.WaitForObjectAsync(cancellationToken);
            roots.Add(window.Explorer.Tree.SelectedRows.Single().Parent!.Parent!);
        }

        // Assert
        await Assert.That(roots).IsEquivalentTo(window.Explorer.Tree.Root.Children, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Open_ObjectWithoutOwner_ClearsSelection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var rowsOfWall = window.Explorer.Tree.SelectedRows;

        // Act
        await desktop.RequestWindowAsync(cancellationToken, new Color(170, 92, 70));
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(rowsOfWall).HasSingleItem();
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEmpty();
        await Assert.That(window.Inspector.Path).HasSingleItem();
    }

    [Test]
    public async Task Grouping_OpenFace_PreservesMarkedWall(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await PickAsync(desktop, window, PickKind.Face, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var path = window.Inspector.Path;
        var visibleElementIds = new List<long?>();

        // Act
        foreach (var grouping in new[] { TreeGrouping.Level, TreeGrouping.Class, TreeGrouping.Category })
        {
            window.Explorer.Grouping = grouping;
            await window.WaitForObjectAsync(cancellationToken);
            visibleElementIds.Add(window.FindRows().SingleOrDefault(row => window.Explorer.Tree.SelectedRows.Contains(row))?.Object?.Element?.ElementId);
        }

        // Assert
        await Assert.That(visibleElementIds).IsEquivalentTo(Enumerable.Repeat<long?>(desktop.Walls[0].Id, 3));
        await Assert.That(window.Inspector.Path).IsEqualTo(path);
    }

    [Test]
    public async Task Search_OpenElement_IsMarkedInResultAndAfterSearch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[2];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForObjectAsync(cancellationToken);

        // Act
        window.Explorer.SearchText = $"{wall.Id}";
        await window.WaitAsync(() => window.Explorer.Tree.Root.Children.Length == 1 && window.Explorer.Tree.Root.Children[0].Children.Length == 0, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var rowsOfResult = window.Explorer.Tree.SelectedRows;
        window.Explorer.SearchText = string.Empty;
        await window.WaitAsync(() => window.Explorer.Tree.Root.Children is [{ Children.Length: > 0 }], cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(rowsOfResult.Select(row => row.Object?.Element?.ElementId)).IsEquivalentTo(new long?[] { wall.Id });
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(row => row.Object?.Element?.ElementId)).IsEquivalentTo(new long?[] { wall.Id });
        await Assert.That(window.FindRows()).Contains(window.Explorer.Tree.SelectedRows[0]);
    }

    [Test]
    public async Task ReloadObjects_RequestForRowIsRunning_ScrollsToRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var wall = desktop.Walls[2];
        desktop.Addin.Revit.Delay = RequestDelay;
        var opening = desktop.RequestWindowAsync(cancellationToken, wall);

        await ConnectedDesktop.WaitAsync(() =>
        {
            _timeProvider.Advance(RequestDelay);
            ConnectedDesktop.Settle();

            return desktop.Windows is [{ ViewModel.Explorer: { IsFindingRows: true, Tree.HasFirstLevel: true } }];
        }, cancellationToken);

        var window = desktop.Windows[0];
        var rowsBeforeReload = window.Explorer.Tree.SelectedRows;

        // Act
        window.Explorer.ReloadObjects();
        desktop.Addin.Revit.Delay = TimeSpan.Zero;
        _timeProvider.Advance(RequestDelay);
        await opening;
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(rowsBeforeReload).IsEmpty();
        await Assert.That(window.Explorer.SelectedObjects.Select(static selectedObject => selectedObject.Element?.ElementId)).IsEquivalentTo(new long?[] { wall.Id });
        await Assert.That(window.Explorer.Tree.SelectedRows).HasSingleItem();
        await Assert.That(window.FindRows()).Contains(window.Explorer.Tree.SelectedRows[0]);
    }

    [Test]
    public async Task Refresh_RowsDuringRequest_SelectsCurrentRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var levels = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels").ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Levels"), cancellationToken);
        desktop.AfterNextObjects(() => desktop.Addin.Revit.IsDialogOpen = true);
        desktop.Addin.Selection.Select([levels[1], levels[2]]);
        await window.WaitAsync(() => window.Explorer.IsFindingRows, cancellationToken);

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [levels[0]]);
        window.Explorer.RefreshCommand.Execute(null);
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows is { Count: 2 } rows && rows.All(static row => row.IsLoaded), cancellationToken);
        var selectedObjects = await window.Explorer.DescribeSelectionAsync();

        // Assert
        await Assert.That(selectedObjects.Select(static selectedObject => selectedObject.Element?.ElementId)).IsEquivalentTo(new long?[] { levels[1].Id, levels[2].Id });
        await Assert.That(window.Explorer.Tree.SelectedRows).All(window.Explorer.Tree.Contains);
    }

    [Test]
    public async Task Follow_NextObject_ChangesRowTogetherWithList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var walls = desktop.Walls;
        var window = await desktop.RequestWindowAsync(cancellationToken, walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var states = new List<(string Name, long? ElementId)> { GetState() };

        // Act
        desktop.Addin.Selection.Select([walls[1]]);
        await window.WaitAsync(() =>
        {
            states.Add(GetState());

            return states[^1].ElementId == walls[1].Id;
        }, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(states.Distinct()).IsEquivalentTo([($"Wall {walls[0].Id}", walls[0].Id), ($"Wall {walls[1].Id}", (long?)walls[1].Id)], CollectionOrdering.Matching);

        (string, long?) GetState()
        {
            return (window.Inspector.CurrentStep!.Target.Name, window.Explorer.Tree.SelectedRows.SingleOrDefault()?.Object?.Element?.ElementId);
        }
    }

    [Test]
    public async Task Follow_NextObjectWithoutResponse_ClearsRowTogetherWithList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        desktop.AfterNextObjects(() => desktop.Addin.Revit.IsDialogOpen = true);

        // Act
        desktop.Addin.Selection.Select([desktop.Walls[1]]);
        await window.WaitAsync(() => window.IsReplacing, cancellationToken);
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay - TimeSpan.FromMilliseconds(1));
        ConnectedDesktop.Settle();
        var rowsBeforeDelay = window.Explorer.Tree.SelectedRows;
        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await window.WaitAsync(() => !window.IsReplacing, cancellationToken);

        // Assert
        await Assert.That(rowsBeforeDelay).HasSingleItem();
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEmpty();
    }

    [Test]
    public async Task Follow_HiddenMemberNeverEnds_MarksObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        desktop.Addin.Revit.Session.MemberDelay = new SlowMembers(SlowMemberDuration, "Width");
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!);
        window.Resize(window.MinWidth, window.MinHeight);
        await window.WaitForObjectAsync(cancellationToken);
        desktop.Addin.Revit.Delay = RequestDelay;
        var startTime = _timeProvider.GetUtcNow();

        // Act
        desktop.Addin.Selection.Select([desktop.Walls[0]]);
        await AdvanceAsync(window, () => window.OpenedObject?.Element?.ElementId == desktop.Walls[0].Id && !window.Explorer.IsFindingRows, cancellationToken);

        // Assert
        await Assert.That(_timeProvider.GetUtcNow() - startTime).IsLessThan(SlowMemberDuration).Because("the member ends after the requests of the tree");
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(row => row.Object?.Element?.ElementId)).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
        await Assert.That(window.GetMember("Width").IsUnread).IsTrue();
    }

    [Test]
    public async Task Pick_HiddenMemberNeverEnds_MarksWallAndNamesPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        desktop.Addin.Revit.Session.MemberDelay = new SlowMembers(SlowMemberDuration, "XVector");
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(window.MinWidth, window.MinHeight);
        await window.WaitForRowsAsync(cancellationToken);
        window.Explorer.PickCommand.Execute(PickKind.Face);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind is PickKind.Face, cancellationToken);
        desktop.Addin.Revit.Delay = RequestDelay;
        var startTime = _timeProvider.GetUtcNow();

        // Act
        desktop.Addin.Selection.CompletePick(isCanceled: false);
        await AdvanceAsync(window, () => window.Inspector.HasPath && !window.Explorer.IsFindingRows, cancellationToken);

        // Assert
        await Assert.That(_timeProvider.GetUtcNow() - startTime).IsLessThan(SlowMemberDuration).Because("the member ends after the requests of the tree");
        await Assert.That(window.Explorer.Tree.SelectedRows.Select(row => row.Object?.Element?.ElementId)).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
        await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo([$"Wall {desktop.Walls[0].Id}", "PlanarFace"], CollectionOrdering.Matching);
        await Assert.That(window.GetMember("XVector").IsUnread).IsTrue();
    }

    [Test]
    public async Task Follow_ClassWithKnownMembers_MarksRowBeforeLastVisibleMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var nextWall = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[^1];
        DirectRequests.Current!.Duration = RequestDelay;
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await AdvanceAsync(window, () => window.Members.Count > 0, cancellationToken);
        window.Inspector.Cancel();

        // Act
        desktop.Addin.Selection.Select([nextWall]);
        await AdvanceAsync(window, () => window.Explorer.Tree.SelectedRows is [{ Object.Element: { } element }] && element.ElementId == nextWall.Id, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.OpenedObject!.Element!.ElementId).IsEqualTo(nextWall.Id);
            await Assert.That(window.VisibleRows.Any(row => row.IsUnread)).IsTrue();
        }
    }

    [Test]
    public async Task Open_ValueWithKnownMembers_MarksRowBeforeLastVisibleMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Explorer.Grouping = TreeGrouping.Class;
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        DirectRequests.Current!.Duration = RequestDelay;

        // Act
        window.GetMember("Host").OpenCommand.Execute(null);
        await AdvanceAsync(window, () => window.Explorer.Tree.SelectedRows is [{ Object.Type: "Autodesk.Revit.DB.Wall" }], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(window.VisibleRows.Any(row => row.IsUnread)).IsTrue();
        }
    }

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task Follow_DoorsInClosedBranch_SelectsTheirRows(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var doors = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").GroupBy(static door => door.Level).First().ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Explorer.Grouping = grouping;
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        desktop.Addin.Selection.Select(doors);
        await window.WaitForSelectionAsync(doors.Length, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetSelectedIds(window)).IsEquivalentTo(GetIds(doors));
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(GetIds(doors));
            await Assert.That(window.FindRows().Select(row => row.Object?.Element?.ElementId)).Contains(doors[0].Id);
            await Assert.That(window.Inspector.CurrentStep!.Target.Name).IsEqualTo($"{doors.Length} objects");
            await Assert.That(desktop.Requests!.Count("tree/getBranches")).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Follow_ElementsInTwoBranches_OpensBothBranches(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        SampleElement[] elements = [desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[1], desktop.Walls[7]];
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        desktop.Addin.Selection.Select(elements);
        await window.WaitForSelectionAsync(elements.Length, cancellationToken);

        // Assert
        var visibleElementIds = Enumerable.Range(0, window.Explorer.Tree.Source.Rows.Count).Select(index => ((ExplorerRow)window.Explorer.Tree.Source.Rows[index].Model!).Object?.Element?.ElementId);

        await Assert.That(GetSelectedIds(window)).IsEquivalentTo(GetIds(elements));
        await Assert.That(visibleElementIds.Intersect(GetIds(elements))).Count().IsEqualTo(elements.Length);
    }

    [Test]
    public async Task Follow_ElementInMissingPage_SelectsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var panels = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Curtain Panels").GroupBy(panel => panel.Name).First().ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, panels[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var pageCount = desktop.Requests!.Count("tree/getChildren");

        // Act
        desktop.Addin.Selection.Select([panels[0], panels[^1]]);
        await window.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);

        // Assert
        await Assert.That(GetSelectedIds(window)).IsEquivalentTo(GetIds([panels[0], panels[^1]]));
        await Assert.That(desktop.Requests.Count("tree/getChildren") - pageCount).IsEqualTo(1);
    }

    [Test]
    public async Task Follow_ElementsOfTooManyPages_SelectsRowsOfLoadedPages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Large, timeProvider: _timeProvider);
        var panels = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Curtain Panels").GroupBy(panel => panel.Name).First().ToArray();
        var elements = panels.Where((_, index) => index % ExplorerReader.PageSize == 0).Take(RowFinder.PageLimit + 1).ToArray();

        // Act, Assert
        await FollowInPartsAsync(desktop, elements, selectedRowCount: 1, elements[2], cancellationToken);
    }

    [Test]
    public async Task Follow_ElementsAboveLimit_SelectsRowsOfLoadedPages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, modelSize: ModelSize.Large, timeProvider: _timeProvider);
        var elements = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Curtain Panels").GroupBy(panel => panel.Name).First().Take(RowFinder.ObjectLimit + 1).ToArray();

        // Act, Assert
        await FollowInPartsAsync(desktop, elements, ExplorerReader.PageSize, elements[2 * ExplorerReader.PageSize], cancellationToken);
    }

    [Test]
    public async Task Show_ReturnToSeveralElements_SelectsTheirRowsWithoutRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        SampleElement[] elements = [..desktop.Walls.Take(3)];
        var window = await desktop.RequestWindowAsync(cancellationToken, elements);
        await window.WaitForSelectionAsync(elements.Length, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(elements.Length, cancellationToken);
        window.Comparison.SelectedRow = window.Comparison.Rows[1];
        window.ObjectTable.Focus();
        window.Press(PhysicalKey.Enter);
        await window.WaitForObjectAsync(cancellationToken);
        var rowsOfElement = window.Explorer.Tree.SelectedRows;
        var requestCount = desktop.Requests!.Count("tree/getBranches");

        // Act
        window.Press(PhysicalKey.Backspace);
        await window.WaitForSelectionAsync(elements.Length, cancellationToken);

        // Assert
        await Assert.That(rowsOfElement).HasSingleItem();
        await Assert.That(GetSelectedIds(window)).IsEquivalentTo(GetIds(elements));
        await Assert.That(desktop.Requests.Count("tree/getBranches")).IsEqualTo(requestCount);
    }

    [Test]
    public async Task Follow_ElementsWithoutDescriptions_MarksRowsTogetherWithSet(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var panels = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Curtain Panels").Take(3 * ExplorerReader.PageSize).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var states = new List<(bool IsSet, int SelectedRowCount)> { GetState() };

        // Act
        desktop.Addin.Selection.Select(panels);
        await window.WaitAsync(() =>
        {
            states.Add(GetState());

            return states[^1].SelectedRowCount == panels.Length;
        }, cancellationToken);

        // Assert
        await Assert.That(states.Distinct()).IsEquivalentTo([(false, 1), (true, panels.Length)], CollectionOrdering.Matching);

        (bool, int) GetState()
        {
            return (window.Inspector.CurrentStep is ComparisonStep, window.Explorer.Tree.SelectedRows.Count);
        }
    }

    [Test]
    public async Task Follow_ElementOfOpeningDocument_SelectsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);

        // Act
        var activeDocument = desktop.Addin.Revit.Session.ActiveDocument!;
        var level = desktop.Addin.Revit.OpenDocument(ModelSize.Empty).GetElements("Levels")[0];
        desktop.Addin.Revit.ActivateDocument(activeDocument);
        await desktop.RequestWindowAsync(cancellationToken, level);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows is [{ Object.Element.ElementId: var elementId }] && elementId == level.Id, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows.Single().Parent!.Parent).IsEqualTo(window.Explorer.Tree.Root.Children[1]);
    }

    /// <summary>
    ///     Selects elements whose rows require too many pages, scrolls to the next selected row, and asserts the rows before and after it.
    /// </summary>
    private static async Task FollowInPartsAsync(ConnectedDesktop desktop, SampleElement[] elements, int selectedRowCount, SampleElement nextElement, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var pageCount = desktop.Requests!.Count("tree/getChildren");

        // Act
        desktop.Addin.Selection.Select(elements);
        await window.WaitForSelectionAsync(selectedRowCount, cancellationToken);
        var pageCountOfSelection = desktop.Requests.Count("tree/getChildren") - pageCount;
        var selectedIds = GetSelectedIds(window);
        var firstRow = window.Explorer.Tree.SelectedRows[0];

        window.FindVisible<TreeDataGrid>().Single().RowsPresenter!.BringIntoView(window.Explorer.Tree.Reveal([firstRow]) + 2 * ExplorerReader.PageSize);
        await window.WaitAsync(() => GetSelectedIds(window).Contains(nextElement.Id), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pageCountOfSelection).IsLessThanOrEqualTo(GetLevel(firstRow) + 1).Because("only the branch of the first element opens");
            await Assert.That(selectedIds).IsEquivalentTo(GetIds(elements.Take(selectedRowCount)));
            await Assert.That(GetSelectedIds(window)).Contains(elements[0].Id);
            await Assert.That(window.SelectedElementIds).Count().IsEqualTo(elements.Length);
        }
    }

    private static long?[] GetSelectedIds(MainWindow window)
    {
        return [..window.Explorer.Tree.SelectedRows.Select(row => row.Object?.Element?.ElementId)];
    }

    private static long?[] GetIds(IEnumerable<SampleElement> elements)
    {
        return [..elements.Select(element => (long?)element.Id)];
    }

    /// <summary>
    ///     Completes one request after another until a condition is true.
    /// </summary>
    private Task AdvanceAsync(MainWindow window, Func<bool> condition, CancellationToken cancellationToken)
    {
        return window.WaitAsync(() =>
        {
            var isCompleted = condition.Invoke();
            _timeProvider.Advance(isCompleted ? TimeSpan.Zero : RequestDelay);

            return isCompleted;
        }, cancellationToken);
    }

    private static async Task PickAsync(ConnectedDesktop desktop, MainWindow window, PickKind kind, CancellationToken cancellationToken)
    {
        window.Explorer.PickCommand.Execute(kind);
        await window.WaitAsync(() => desktop.Addin.Selection.ActivePickKind == kind, cancellationToken);
        desktop.Addin.Selection.CompletePick(isCanceled: false);
        await window.WaitAsync(() => window.Explorer.PickCommand.ExecutionTask is { IsCompleted: true }, cancellationToken);
    }

    private static int GetLevel(ExplorerRow row)
    {
        return row.Parent is { } parent ? GetLevel(parent) + 1 : 0;
    }
}
