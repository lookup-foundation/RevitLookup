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
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Reference;
using RevitLookup.Desktop.Reference.Tree;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Menus;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Reference;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class IdentifierTreeTests
{
    [Test]
    public async Task Open_Revit2027_ShowsClassesWithCounts(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        await window.OpenReferenceAsync(cancellationToken);

        // Assert
        await Assert.That(window.Reference.Tree.Tree.Nodes.Select(static node => $"{node.Name} {node.CountText}")).IsEquivalentTo(
        [
            "All identifiers 9,910",
            "BuiltInParameter 3,846",
            "BuiltInCategory 1,222",
            "DisciplineTypeId 8",
            "GroupTypeId 128",
            "ParameterTypeId 3,805",
            "SpecTypeId 167",
            "SymbolTypeId 401",
            "UnitTypeId 333"
        ], CollectionOrdering.Matching);
        await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("All identifiers");
    }

    [Test]
    public async Task Open_Revit2021_ShowsOnlyItsClasses(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, revitVersion: 2021);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        await window.OpenReferenceAsync(cancellationToken);

        // Assert
        await Assert.That(window.Reference.Tree.Tree.Nodes.Skip(1).Select(static node => node.Name)).IsEquivalentTo(["BuiltInParameter", "BuiltInCategory", "SpecTypeId", "SymbolTypeId", "UnitTypeId"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Search_ControlK_FindsIdentifiersOfAllClasses(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("UnitTypeId");
        var unitCount = window.TableNames.Count;

        // Act
        window.Press(PhysicalKey.K, RawInputModifiers.Control);
        window.KeyTextInput("walls");
        ConnectedDesktop.Settle();
        var nodes = window.Reference.Tree.Tree.Nodes;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(nodes.Select(static node => node.Name)).Contains("BuiltInParameter").And.Contains("BuiltInCategory").And.DoesNotContain("UnitTypeId");
            await Assert.That(nodes.SelectMany(static node => node.Identifiers)).All(static row => $"{row.Name} {row.Label} {row.Value}".Contains("walls", StringComparison.OrdinalIgnoreCase));
            await Assert.That(window.TableNames.Count).IsEqualTo(unitCount).Because("the search in the tree preserves the table");
        }
    }

    [Test]
    [Arguments("walls")]
    [Arguments("Unknown name")]
    [Arguments("")]
    public async Task PressEscape_SelectedNode_MovesFocusToTree(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("SpecTypeId");
        var nodes = window.Reference.Tree.Tree.Nodes;
        window.Press(PhysicalKey.K, RawInputModifiers.Control);
        window.KeyTextInput(text);
        ConnectedDesktop.Settle();

        // Act
        window.Press(PhysicalKey.Escape);
        ConnectedDesktop.Settle();
        var isTreeFocused = window.FindVisible<TreeDataGrid>().Single().IsKeyboardFocusWithin;
        window.Press(PhysicalKey.ArrowDown);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isTreeFocused).IsTrue();
            await Assert.That(window.Reference.Tree.Tree.SelectedNode).IsEqualTo(nodes[nodes.Index().Single(static node => node.Item.Name == "SpecTypeId").Index + 1]);
        }
    }

    [Test]
    public async Task PressEscape_EmptySearchAboveScrolledTree_PreservesPosition(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("BuiltInParameter");
        window.Press(PhysicalKey.ArrowRight);
        ConnectedDesktop.Settle();
        var tree = window.FindVisible<TreeDataGrid>().Single();
        tree.Scroll!.Offset = new Vector(0, 2_000);
        ConnectedDesktop.Settle();
        window.Press(PhysicalKey.K, RawInputModifiers.Control);

        // Act
        window.Press(PhysicalKey.Escape);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(tree.Scroll.Offset).IsEqualTo(new Vector(0, 2_000));
            await Assert.That(tree.IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task Search_OnlyMatchAndEnter_OpensMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Press(PhysicalKey.K, RawInputModifiers.Control);
        window.KeyTextInput("WALL_USER_HEIGHT_PARAM");
        ConnectedDesktop.Settle();

        // Act
        window.Press(PhysicalKey.Enter);
        await window.WaitForIdentifierAsync("BuiltInParameter.WALL_USER_HEIGHT_PARAM", cancellationToken);
        window.Press(PhysicalKey.K, RawInputModifiers.Control);
        window.Press(PhysicalKey.Escape);

        // Assert
        await Assert.That(window.Reference.Tree.IsSearchOpen).IsFalse();
        await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("WALL_USER_HEIGHT_PARAM");
        await Assert.That(window.FindNodeRow("WALL_USER_HEIGHT_PARAM").IsSelected).IsTrue().Because("the tree scrolls to the marked identifier");
    }

    [Test]
    public async Task Click_NeighborAndClass_OpensMembersAndReturnsToTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("BuiltInCategory");
        window.Reference.SearchText = "OST_Walls";
        await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);
        var neighbor = window.Reference.Tree.Tree.Nodes.Single(static node => node.Name == "BuiltInCategory").Children.SkipWhile(static node => node.Name != "OST_Walls").ElementAt(1);

        // Act
        window.ClickNode(neighbor.Name);
        await window.WaitForIdentifierAsync($"BuiltInCategory.{neighbor.Name}", cancellationToken);
        window.Press(PhysicalKey.Backspace);
        var isInspectingAfterBackspaceInTree = window.Reference.IsInspecting;
        window.Press(PhysicalKey.ArrowLeft);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isInspectingAfterBackspaceInTree).IsTrue().Because("the key belongs to the half with the focus");
            await Assert.That(window.Reference.IsInspecting).IsFalse();
            await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("BuiltInCategory");
            await Assert.That(window.Reference.SearchText).IsEqualTo("OST_Walls");
            await Assert.That(window.Reference.SelectedRow!.Name).IsEqualTo("OST_Walls");
            await Assert.That(window.Table.IsVisible).IsTrue();
        }
    }

    [Test]
    public async Task Menu_IdentifierAndClass_CopyTheirNames(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.ClickNode("DisciplineTypeId");
        window.Press(PhysicalKey.ArrowRight);
        var name = window.Reference.Tree.Tree.SelectedNode!.Children[1].Name;

        // Act
        await window.OpenMenuAsync(window.FindNodeRow("DisciplineTypeId"), cancellationToken);
        var classTexts = window.MenuTexts;
        var className = await window.CopyAsync(() => window.ClickMenu("Copy Name"), cancellationToken);
        window.ClickNode(name);
        await window.WaitForIdentifierAsync($"DisciplineTypeId.{name}", cancellationToken);
        await window.OpenMenuAsync(window.FindNodeRow(name), cancellationToken);
        var identifierTexts = window.MenuTexts;
        var code = await window.CopyAsync(() => window.ClickMenu("Copy C# Expression"), cancellationToken);
        window.ClickNode(name);
        var copiedName = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(classTexts).IsEquivalentTo(["Open in New Window (Shift+Enter)", "", "Copy Name (Ctrl+C)", "", "External Documentation (F1)"], CollectionOrdering.Matching);
            await Assert.That(className).IsEqualTo("DisciplineTypeId");
            await Assert.That(identifierTexts).IsEquivalentTo(["Open in New Window (Shift+Enter)", "", "Copy Name (Ctrl+C)", "Copy Label", "Copy Value", "Copy C# Expression", "", "External Documentation (F1)"], CollectionOrdering.Matching);
            await Assert.That(code).IsEqualTo($"DisciplineTypeId.{name}");
            await Assert.That(copiedName).IsEqualTo(name);
        }
    }

    [Test]
    public async Task PressPageDown_IdentifiersOfClass_ShowsClassAtTopWithItsMenu(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        var identifier = ScrollToIdentifier(window);
        var classRow = window.FindStickyTreeRows().Single();
        var isIdentifierVisible = window.GetPlace(window.FindNodeRow(identifier.Name)).Y >= window.GetPlace(classRow).Bottom;
        await window.OpenMenuAsync(classRow, cancellationToken);
        var name = await window.CopyAsync(() => window.ClickMenu("Copy Name"), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isIdentifierVisible).IsTrue();
            await Assert.That(name).IsEqualTo("BuiltInCategory");
            await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("BuiltInCategory");
            await Assert.That(window.Table.IsVisible).IsTrue();
        }
    }

    [Test]
    public async Task DoubleClick_StickyClass_ShowsItInItsPlaceWithItsIdentifiers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        ScrollToIdentifier(window);
        var classRow = window.FindStickyTreeRows().Single();
        var place = window.GetPlace(classRow);

        // Act
        window.Click(classRow);
        window.Click(window.FindNodeRow("BuiltInCategory"));

        // Assert
        var node = window.Reference.Tree.Tree.SelectedNode!;
        using (Assert.Multiple())
        {
            await Assert.That(node.Name).IsEqualTo("BuiltInCategory");
            await Assert.That(window.FindStickyTreeRows()).IsEmpty();
            await Assert.That(window.GetPlace(window.FindNodeRow(node.Name)).Y).IsEqualTo(place.Y);
            await Assert.That(window.FindNodeRow(node.Children[0].Name).IsVisible).IsTrue();
        }
    }

    [Test]
    public async Task Menu_OpenInNewWindow_OpensSameIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindNodeRow("OST_Walls"), cancellationToken);
        window.ClickMenu("Open in New Window");
        await window.WaitAsync(() => desktop.Windows is [_, { IsVisible: true }], cancellationToken);
        var newWindow = desktop.Windows[1];
        await newWindow.WaitForIdentifierAsync("BuiltInCategory.OST_Walls", cancellationToken);

        // Assert
        await Assert.That(newWindow.Reference.Inspector.Path.Single().Target.Name).IsEqualTo("Walls");
        await Assert.That(newWindow.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("OST_Walls");
    }

    /// <summary>
    ///     Expands the class of the categories and selects an identifier two pages below it.
    /// </summary>
    /// <returns>The identifier.</returns>
    private static IdentifierNode ScrollToIdentifier(MainWindow window)
    {
        window.ClickNode("BuiltInCategory");
        window.Press(PhysicalKey.ArrowRight);
        window.Press(PhysicalKey.PageDown);
        window.Press(PhysicalKey.PageDown);

        return window.Reference.Tree.Tree.SelectedNode!;
    }
}
