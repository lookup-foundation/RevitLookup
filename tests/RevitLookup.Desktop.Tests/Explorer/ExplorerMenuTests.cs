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
using Avalonia.Interactivity;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ExplorerMenuTests
{
    [Test]
    public async Task Open_Element_ShowsCommandsWithKeys(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenMaterialsAsync(desktop, cancellationToken);
        await window.SelectAsync(window.FindRow("Materials").Children[0], cancellationToken);

        // Act
        window.Press(PhysicalKey.ContextMenu);
        await window.WaitForMenuAsync(cancellationToken);
        var texts = window.MenuTexts;
        window.ClickMenu("Copy");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEquivalentTo(["Open in New Window (Shift+Enter)", string.Empty, "Select in Revit (F6)", "Zoom to Selection (F7)", "Delete (Delete)", string.Empty, "Copy", string.Empty, "External Documentation (F1)"], CollectionOrdering.Matching);
            await Assert.That(window.MenuTexts.Skip(texts.Count)).IsEquivalentTo(["Path", "Terminal Command", "C# Expression", string.Empty, "ID (Ctrl+C)", "Object Name", "JSON"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Open_Group_ShowsNoCommandOfElementAndCopiesName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenMaterialsAsync(desktop, cancellationToken);
        await window.SelectAsync(window.FindRow("Materials"), cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindTreeRow(window.FindRow("Materials")), cancellationToken);
        var texts = window.MenuTexts;
        window.ClickMenu("Copy");
        var text = await window.CopyAsync(() => window.ClickMenu("Object Name"), cancellationToken);

        // Assert
        await Assert.That(texts).IsEquivalentTo(["Open in New Window (Shift+Enter)", string.Empty, "Copy"], CollectionOrdering.Matching);
        await Assert.That(text).IsEqualTo("Materials");
    }

    [Test]
    public async Task Copy_RowsSelectedFromEnd_CopiesIdsInOrderOfTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenMaterialsAsync(desktop, cancellationToken);
        var rows = window.FindRow("Materials").Children;
        await window.SelectAsync(rows[4], cancellationToken);
        await window.SelectAsync(rows[2], cancellationToken, RawInputModifiers.Control);
        await window.SelectAsync(rows[0], cancellationToken, RawInputModifiers.Control);

        // Act
        await window.OpenMenuAsync(window.FindTreeRow(rows[2]), cancellationToken);
        window.ClickMenu("Copy");
        var text = await window.CopyAsync(() => window.ClickMenu("IDs"), cancellationToken);

        // Assert
        await Assert.That(text.Split(Environment.NewLine)).IsEquivalentTo(new[] { rows[0], rows[2], rows[4] }.Select(row => $"{desktop.FindElement(row).Id}"), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Click_OpenInNewWindow_OpensSameElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenMaterialsAsync(desktop, cancellationToken);
        var row = window.FindRow("Materials").Children[1];
        await window.SelectAsync(row, cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindTreeRow(row), cancellationToken);
        window.ClickMenu("Open in New Window");
        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        var newWindow = desktop.Windows[1];
        await newWindow.WaitAsync(() => newWindow.Explorer.ObjectPath.SelectedObjects.Count > 0, cancellationToken);

        // Assert
        await Assert.That(newWindow.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.FindElement(row).Id });
    }

    [Test]
    public async Task Click_CommandOfRule_OpensFoundMessages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);
        var rules = window.FindRow("Performance adviser");
        await window.ExpandAsync(rules, cancellationToken);
        var rule = rules.Children[0];
        await window.SelectAsync(rule, cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindTreeRow(rule), cancellationToken);
        window.ClickMenu("Check the Model");
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects is [{ Type: "Autodesk.Revit.DB.FailureMessage" }, ..], cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
    }

    [Test]
    public async Task Select_RowAfterCommandOfRule_ReleasesFoundMessages(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);
        var rules = window.FindRow("Performance adviser");
        await window.ExpandAsync(rules, cancellationToken);
        var rule = rules.Children[0];
        await window.SelectAsync(rule, cancellationToken);

        // Act
        await window.OpenMenuAsync(window.FindTreeRow(rule), cancellationToken);
        window.ClickMenu("Check the Model");
        await window.WaitAsync(() => window.Explorer.ObjectPath.SelectedObjects is [{ Type: "Autodesk.Revit.DB.FailureMessage" }, ..], cancellationToken);
        var messageIds = window.Explorer.ObjectPath.ObjectIds;
        await window.SelectAsync(rules.Children[1], cancellationToken);
        await window.WaitAsync(() => window is { IsReplacing: false, Explorer.ObjectPath.SelectedObjects.Count: 1 }, cancellationToken);

        // Assert
        await Assert.That(openObjects.Retain(messageIds)).IsEmpty();
    }

    [Test]
    public async Task Press_F1_OpensPageOnlyIfDocumentationHasIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var handledKeys = new List<bool>();
        window.AddHandler(InputElement.KeyDownEvent, (_, eventArgs) => handledKeys.Add(eventArgs.Handled), RoutingStrategies.Bubble, handledEventsToo: true);

        // Act
        window.Select("Width");
        var page = window.Inspector.FindDocumentation();
        window.Press(PhysicalKey.F1);
        window.Select("IsJoinAllowedAtEnd()");
        var extensionPage = window.Inspector.FindDocumentation();
        window.Press(PhysicalKey.F1);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(page?.AbsoluteUri).IsEqualTo("https://www.revitapidocs.com/2027/b8ebbd5d-b4ec-e98d-f16c-edcca14f921d.htm");
            await Assert.That(extensionPage).IsNull();
            await Assert.That(handledKeys).IsEquivalentTo([true, false], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Press_F1AfterRefreshOfTree_OpensPageOfMarkedRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        window.Click(window.Explorer.Tree.SelectedRows[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var expectedPage = window.Explorer.FindDocumentation();
        window.Press(PhysicalKey.F5);
        await window.WaitAsync(() => window.Explorer.Loader.Loading.IsCompleted && window.Explorer.Tree.SelectedRows is [{ Object: null }], cancellationToken);
        var isHandled = false;
        window.AddHandler(InputElement.KeyDownEvent, (_, eventArgs) => isHandled = eventArgs.Handled, RoutingStrategies.Bubble, handledEventsToo: true);

        // Act
        window.Press(PhysicalKey.F1);
        var page = await window.Explorer.FindDocumentationAsync();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isHandled).IsTrue();
            await Assert.That(page).IsNotNull().And.IsEqualTo(expectedPage);
        }
    }

    [Test]
    public async Task Press_EscapeWithoutActiveOperation_IsNotHandled(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var isHandled = true;
        window.AddHandler(InputElement.KeyDownEvent, (_, eventArgs) => isHandled = eventArgs.Handled, RoutingStrategies.Bubble, handledEventsToo: true);
        window.RowList.Focus();

        // Act
        window.Press(PhysicalKey.Escape);

        // Assert
        await Assert.That(isHandled).IsFalse();
    }

    private static async Task<LookupWindow> OpenMaterialsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.ExpandAsync(window.FindRow("Materials"), cancellationToken);

        return window;
    }
}
