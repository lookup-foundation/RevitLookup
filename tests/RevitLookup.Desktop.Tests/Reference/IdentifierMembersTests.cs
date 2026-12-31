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
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Menus;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Reference;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class IdentifierMembersTests
{
    [Test]
    [Arguments("BuiltInParameter.ALL_MODEL_MARK", "Autodesk.Revit.DB.Parameter", "Mark")]
    [Arguments("BuiltInCategory.OST_Walls", "Autodesk.Revit.DB.Category", "Walls")]
    [Arguments("SpecTypeId.Boolean.YesNo", "Autodesk.Revit.DB.ForgeTypeId", "autodesk.spec.aec:yesNo-1.0.0")]
    public async Task OpenMembers_Enter_ShowsObjectOfClass(string code, string expectedType, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        await window.OpenMembersAsync(code, cancellationToken);

        // Assert
        var target = window.Reference.Inspector.Path.Single().Target;
        using (Assert.Multiple())
        {
            await Assert.That(((MembersStep)window.Reference.Inspector.CurrentStep!).InspectedObject!.Type).IsEqualTo(expectedType);
            await Assert.That(target.Name).IsEqualTo(expectedName);
            await Assert.That(window.FindVisible<InspectorView>().Single().IsKeyboardFocusWithin).IsTrue();
            await Assert.That(window.FindVisible<DataGrid>()).IsEmpty();
            await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Identifier!.Code).IsEqualTo(code);
            await Assert.That(window.FindVisible<TreeDataGridRow>().Where(static row => row.IsSelected)).HasSingleItem().Because("the tree scrolls to the identifier");
        }
    }

    [Test]
    public async Task OpenMembers_DoubleClickAndBackspace_ReturnsToSameTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        window.Reference.SearchText = "wall_";
        ConnectedDesktop.Settle();
        var names = window.TableNames;

        // Act
        window.ClickTableRow("WALL_BASE_OFFSET", count: 2);
        await window.WaitForIdentifierAsync("BuiltInParameter.WALL_BASE_OFFSET", cancellationToken);
        window.Press(PhysicalKey.Backspace);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Reference.IsInspecting).IsFalse();
            await Assert.That(window.TableNames).IsEquivalentTo(names, CollectionOrdering.Matching);
            await Assert.That(window.Reference.SelectedRow!.Name).IsEqualTo("WALL_BASE_OFFSET");
            await Assert.That(window.FindTableRow("WALL_BASE_OFFSET").IsSelected).IsTrue();
            await Assert.That(window.Table.IsKeyboardFocusWithin).IsTrue();
            await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("All identifiers");
            await Assert.That(((TextBox)window.Layout.SearchBox!).Text).IsEqualTo("wall_");
        }
    }

    [Test]
    public async Task OpenMembers_LinkedValueAndBackspace_ReturnsStepByStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        await window.OpenMembersAsync("BuiltInParameter.WALL_BASE_OFFSET", cancellationToken);
        var inspector = window.Reference.Inspector;
        inspector.CurrentStep!.Rows.OfType<MemberRow>().Single(static row => row.Name == "Definition").OpenCommand.Execute(null);
        await window.WaitForElementsAsync(cancellationToken);
        var pathLength = inspector.Path.Count;

        // Act
        window.Press(PhysicalKey.Backspace);
        var isInspectingAfterFirstKey = window.Reference.IsInspecting;
        await window.WaitForElementsAsync(cancellationToken);
        window.Press(PhysicalKey.Backspace);

        // Assert
        await Assert.That(pathLength).IsEqualTo(2);
        await Assert.That(isInspectingAfterFirstKey).IsTrue();
        await Assert.That(window.Reference.IsInspecting).IsFalse();
    }

    [Test]
    [Arguments("BuiltInParameter.INVALID", "No such parameter in the document")]
    [Arguments("BuiltInCategory.INVALID", "No such category in the document")]
    public async Task OpenMembers_IdentifierWithoutObject_StatesReason(string code, string expectedTitle, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        await window.OpenMembersAsync(code, cancellationToken);
        var emptyState = window.FindVisible<EmptyState>().Single();
        var codeText = window.FindVisible<SelectableTextBlock>().Last();
        codeText.SelectAll();
        var copiedCode = await window.CopyAsync(codeText.Copy, cancellationToken);

        // Assert
        await Assert.That(emptyState.Header).IsEqualTo(expectedTitle);
        await Assert.That(window.FindVisible<Button>().Single(static button => button.Content is "Try Again").IsFocused).IsTrue();
        await Assert.That(window.FindVisible<InspectorToolsView>()).IsEmpty();
        await Assert.That(copiedCode).IsEqualTo(code).Because("the pane describes the identifier");
        await Assert.That(emptyState.Description).IsEqualTo($"The active document doesn't contain the {(code.Contains("Parameter") ? "parameter" : "category")} INVALID.");
    }

    [Test]
    public async Task OpenMembers_ClosedDocument_OpensOnlyTypeId(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);
        var failure = window.Reference.Failure;
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        window.FindVisible<Button>().Single(static button => button.Content is "Try Again").Command!.Execute(window.Reference.OpenIdentifier);
        await window.WaitAsync(() => window.Reference.HasMembers, cancellationToken);
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(failure!.Title).IsEqualTo("No open document");
        await Assert.That(window.Reference.Inspector.Path.Single().Target.Name).IsEqualTo("Walls");
    }

    [Test]
    public async Task TryAgain_OpenDialog_ShowsThatRequestWaits(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        await window.OpenMembersAsync("BuiltInCategory.INVALID", cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Click(window.FindVisible<Button>().Single(static button => button.Content is "Try Again"));
        await desktop.ReportWaitAsync(cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => !window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
        await Assert.That(window.Reference.Failure!.Title).IsEqualTo("No such category in the document");
    }

    [Test]
    public async Task Press_EscapeDuringOpening_PreservesTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Reference.SelectedRow = window.GetIdentifier("BuiltInCategory.OST_Walls");
        window.Table.Focus();
        window.Press(PhysicalKey.Enter);
        var markedName = window.Reference.Tree.Tree.SelectedNode!.Name;

        // Act
        window.Press(PhysicalKey.Escape);
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitForElementsAsync(cancellationToken);

        // Assert
        await Assert.That(markedName).IsEqualTo("OST_Walls");
        await Assert.That(window.Reference.IsInspecting).IsFalse();
        await Assert.That(window.Reference.Tree.Tree.SelectedNode!.Name).IsEqualTo("All identifiers");
    }

    [Test]
    public async Task OpenMembers_SeveralIdentifiers_ReleasesPreviousObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var count = openObjects.Count;

        // Act
        foreach (var code in new[] { "SpecTypeId.Area", "SpecTypeId.Length", "SpecTypeId.Volume" })
        {
            window.Reference.OpenMembersCommand.Execute(window.GetIdentifier(code));
            await window.WaitForIdentifierAsync(code, cancellationToken);
        }

        window.Press(PhysicalKey.Backspace);

        // Assert
        await Assert.That(window.Reference.IsInspecting).IsFalse();
        await Assert.That(openObjects.Count).IsEqualTo(count);
    }
}
