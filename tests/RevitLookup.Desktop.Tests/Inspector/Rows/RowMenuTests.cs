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

using Autodesk.Revit.UI;
using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Tests.Objects.Menus;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Rows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RowMenuTests
{
    [Test]
    public async Task Open_MemberWithElement_ShowsCommandsWithKeys(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindListRow("WallType"), cancellationToken);
        var texts = window.MenuTexts;
        window.ClickMenu("Copy");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEquivalentTo(["Open Value (Enter)", "Open in New Window (Shift+Enter)", "Evaluate Again (F8)", "Edit (F2)", string.Empty, "Select in Revit (F6)", "Zoom to Selection (F7)", "Delete (Delete)", string.Empty, "Pin to Top", "Refresh (F5)", string.Empty, "Copy Value (Ctrl+C)", "Copy", string.Empty, "External Documentation (F1)"], CollectionOrdering.Matching);
            await Assert.That(window.MenuTexts.Skip(texts.Count)).IsEquivalentTo(["Member Name", "Name and Value", "Path", "Terminal Command", "C# Expression", string.Empty, "ID", "Object Name", "JSON"], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("Width", "Evaluate Again (F8)", "Open Value")]
    [Arguments("Width", "External Documentation (F1)", "Select in Revit")]
    [Arguments("Flip()", "Evaluate (Enter)", "Copy Value")]
    [Arguments("Flip()", "Evaluate in a Transaction (Alt+F8)", "Evaluate Again")]
    [Arguments("CurtainGrid", "Copy Value (Ctrl+C)", "Evaluate in a Transaction")]
    [Arguments("IsJoinAllowedAtEnd()", "Copy Value (Ctrl+C)", "External Documentation")]
    public async Task Open_Member_ShowsOnlyCommandsThatApply(string name, string expectedCommand, string absentCommand, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindListRow(name), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.MenuTexts).Contains(expectedCommand);
            await Assert.That(window.MenuTexts.Where(text => text.StartsWith(absentCommand, StringComparison.Ordinal))).IsEmpty();
        }
    }

    [Test]
    [Arguments(2022, false)]
    [Arguments(2023, true)]
    public async Task SelectInRevit_CurveOfWall_RequiresRevit2023(int revitVersion, bool isSelectable, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 860);
        await window.WaitForMembersAsync(cancellationToken);
        var edge = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}.Geometry[0][0].Edges[0]", documentId: null, cancellationToken);
        window.Inspector.Open([edge.ObjectId]);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { InspectedObject.Type: "Autodesk.Revit.DB.Edge" } } && window.Members.All(member => !member.IsUnread), cancellationToken);
        await window.ShowMemberAsync("AsCurve()", cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindListRow("AsCurve()"), cancellationToken);
        var texts = window.MenuTexts;
        window.Press(PhysicalKey.Escape);
        window.Press(PhysicalKey.F6);
        window.Press(PhysicalKey.F7);
        await window.WaitAsync(() => window.Inspector is { SelectInRevitCommand.IsRunning: false, ShowInRevitCommand.IsRunning: false }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts.Contains("Select in Revit (F6)")).IsEqualTo(isSelectable);
            await Assert.That(texts.Contains("Zoom to Selection (F7)")).IsEqualTo(isSelectable);
            await Assert.That(desktop.Requests!.Count("selection/select")).IsEqualTo(isSelectable ? 1 : 0);
            await Assert.That(desktop.Requests.Count("selection/show")).IsEqualTo(isSelectable ? 1 : 0);
            await Assert.That(window.Inspector.Runner.ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task ShowInRevit_ElementType_NamesTheLimitOfViews(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("WallType");

        // Act
        window.Press(PhysicalKey.F7);
        await window.WaitAsync(() => window.Inspector.Runner.ErrorMessage is not null, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Runner.ErrorMessage).IsEqualTo("Revit selects and shows only the objects that a view contains.");
    }

    [Test]
    public async Task Open_ObjectThatRevitReleased_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await desktop.GetService<IInspection>().ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = MemberRow.GetObjectIds([window.GetMember("WallType")]) }, cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindListRow("WallType"), cancellationToken);
        await window.WaitAsync(() => window.Inspector.Runner.ErrorMessage is not null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Runner.ErrorMessage).IsEqualTo("Select the object again.");
            await Assert.That(window.MenuTexts).Contains("Open Value (Enter)").And.DoesNotContain("Select in Revit (F6)");
        }
    }

    [Test]
    public async Task Open_MemberWithoutCode_HasNoExpression(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindListRow("GetMaterialArea()"), cancellationToken);
        window.ClickMenu("Copy");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.MenuTexts).Contains("Path");
            await Assert.That(window.MenuTexts).DoesNotContain("C# Expression").Because("the method requires an argument");
        }
    }

    [Test]
    public async Task Open_SeveralMembers_ShowsCommandsOfAllRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("WallType");
        window.Click(window.FindListRow("Width"), RawInputModifiers.Control);

        // Act
        await window.OpenMenuAsync(window.FindListRow("WallType"), cancellationToken);
        var texts = window.MenuTexts;
        window.ClickMenu("Copy");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEquivalentTo(["Select in Revit (F6)", "Zoom to Selection (F7)", "Delete (Delete)", string.Empty, "Refresh (F5)", string.Empty, "Copy Values (Ctrl+C)", "Copy"], CollectionOrdering.Matching);
            await Assert.That(window.MenuTexts.Skip(texts.Count)).IsEquivalentTo(["Member Names", "Names and Values", "Paths", "Terminal Command", "C# Expressions", string.Empty, "ID", "Object Name", "JSON"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Open_CellOfTable_ShowsCommandsOfObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(3).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, [..walls]);
        window.Resize(width: 1400, height: 860);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        window.ShowColumn("Orientation");

        // Act
        await window.OpenMenuAsync(window.GetCells("Orientation")[1], cancellationToken);
        var texts = window.MenuTexts;
        window.ClickMenu("Select in Revit");
        await window.Inspector.SelectInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEquivalentTo(["Open Object", "Open Value (Enter)", "Open in New Window (Shift+Enter)", "Keep Only This Value", string.Empty, "Select in Revit (F6)", "Zoom to Selection (F7)", "Delete (Delete)", string.Empty, "Refresh (F5)", string.Empty, "Copy Value (Ctrl+C)", "Copy", string.Empty, "External Documentation (F1)"], CollectionOrdering.Matching);
            await Assert.That(desktop.Addin.Selection.SelectedElements).IsEquivalentTo([walls[1]]);
        }
    }

    [Test]
    public async Task Open_ObjectOfTable_ShowsItsOwnCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        RevitCommandId[] commands = [.. Enum.GetValues<PostableCommand>().Take(10).Select(static command => new RevitCommandId(command))];
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. commands]);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(commands.Length, cancellationToken);
        var rowWithoutCommand = window.ObjectTable.FindVisible<DataGridRow>().First(static row => row.DataContext is ItemRow { Item.Actions.Count: 0 });

        // Act
        await window.OpenMenuAsync(rowWithoutCommand, cancellationToken);

        // Assert
        await Assert.That(window.MenuTexts).Contains("Run in Revit");
    }

    [Test]
    public async Task ClickMenu_ZoomToSelection_ShowsObjectInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1]);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(2, cancellationToken);
        await window.OpenMenuAsync(window.ObjectTable.FindVisible<DataGridRow>().First(), cancellationToken);

        // Act
        window.ClickMenu("Zoom to Selection");
        await window.Inspector.ShowInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.Requests!.Count("selection/show")).IsEqualTo(1);
    }

    [Test]
    public async Task ClickMenu_CommandOfObject_RunsIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        RevitCommandId[] commands = [.. Enum.GetValues<PostableCommand>().Take(3).Select(static command => new RevitCommandId(command))];
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. commands]);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(commands.Length, cancellationToken);
        await window.OpenMenuAsync(window.ObjectTable.FindVisible<DataGridRow>().First(), cancellationToken);

        // Act
        window.ClickMenu("Run in Revit");
        await window.Inspector.RunActionCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.Requests!.Count("inspection/runAction")).IsEqualTo(1);
    }

    [Test]
    public async Task Open_MenuKey_CopiesValueWithKeyboard(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("StructuralUsage");

        // Act
        window.Press(PhysicalKey.ContextMenu);
        await window.WaitForMenuAsync(cancellationToken);
        var text = await window.CopyAsync(() =>
        {
            // Evaluate Again, Edit, Pin to Top, Refresh, Copy Value
            window.Press(PhysicalKey.ArrowDown);
            window.Press(PhysicalKey.ArrowDown);
            window.Press(PhysicalKey.ArrowDown);
            window.Press(PhysicalKey.ArrowDown);
            window.Press(PhysicalKey.Enter);
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(text).IsEqualTo("NonBearing");
            await Assert.That(window.MenuTexts).IsEmpty();
        }
    }

    [Test]
    public async Task Open_Parameter_OpensParameterItself(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(1400, 1200);
        await window.WaitForMembersAsync(cancellationToken);
        await window.OpenParametersAsync(cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindListRow("Mark"), cancellationToken);
        var texts = window.MenuTexts;
        window.ClickMenu("Open Parameter");
        await window.WaitAsync(() => window.Inspector.Path.Count == 3 && window.Members.Count > 0, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts.Take(4)).IsEquivalentTo(["Open Parameter (Enter)", "Open in New Window (Shift+Enter)", "Edit (F2)", string.Empty], CollectionOrdering.Matching);
            await Assert.That(window.Members.Select(member => member.Name)).Contains("Definition");
        }
    }
}
