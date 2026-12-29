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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Editing;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ValueEditingTests
{
    private const string Height = "Unconnected Height";
    private const string Comments = "Comments";

    [Test]
    public async Task PressF2_NewTextAndEnter_WritesValueAndReturnsFocus(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);
        var previousText = member.Text;
        window.Select(Height);

        // Act
        window.Press(PhysicalKey.F2);
        window.KeyTextInput("2750");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member.Editor is null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Text).IsEqualTo("2750 mm");
            await Assert.That(member.PreviousText).IsEqualTo(previousText);
            await Assert.That(member.CanRestore).IsTrue();
            await Assert.That(desktop.Requests!.Count("editing/write")).IsEqualTo(1);
            await Assert.That(window.FindListRow(Height).IsFocused).IsTrue();
        }
    }

    [Test]
    public async Task EditValue_NarrowList_HidesPreviousValueOnlyInSelectedRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        window.Resize(width: 800, height: 1000);
        window.Select(Height);

        // Act
        await EditAsync(window, window.GetMember(Height), "2750", cancellationToken);
        ConnectedDesktop.Settle();
        var previousWidthInSelectedRow = window.FindListRow(Height).FindVisible<Badge>().Single().Bounds.Width;
        var isComplete = !IsCut(window.FindListRow(Height), "2750 mm");
        window.Select(Comments);
        var previousWidth = window.FindListRow(Height).FindVisible<Badge>().Single().Bounds.Width;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousWidthInSelectedRow).IsEqualTo(0);
            await Assert.That(isComplete).IsTrue().Because("a person reads the complete new value");
            await Assert.That(previousWidth).IsGreaterThan(0);
        }
    }

    [Test]
    public async Task Hover_PreviousValue_ShowsCompleteTextWithoutMovingBadge(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        window.Resize(width: 1200, height: 800);
        var member = window.GetMember(Height);
        var previousText = member.Text;
        await window.Inspector.EditValueCommand.ExecuteAsync(member);
        member.Editor!.Text = "2750";
        await member.Editor.CommitAsync();
        await window.WaitAsync(() => member is { Editor: null, IsPending: false }, cancellationToken);
        window.Select("Area");
        var badge = window.FindListRow(Height).FindVisible<Badge>().Single();
        var place = window.GetPlace(badge);

        // Act
        window.MouseMove(place.Center);
        ConnectedDesktop.Settle();

        // Assert
        var target = (Visual)window.InputHitTest(place.Center)!;

        using (Assert.Multiple())
        {
            await Assert.That(badge.FindVisible<TextBlock>().Single().Text).IsEqualTo($"Previous: {previousText}");
            await Assert.That(window.FindListRow(Height).FindVisible<Button>().Count()).IsEqualTo(2).Because("the pointer shows the buttons of the row");
            await Assert.That(window.GetPlace(badge).Position).IsEqualTo(place.Position);
            await Assert.That(target.GetSelfAndVisualAncestors().OfType<Control>().Select(ToolTip.GetTip).First(static tip => tip is not null)).IsEqualTo($"Previous value: {previousText}");
        }
    }

    [Test]
    public async Task PressF2_ValueWithEllipsis_ContainsCompleteValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Comments);
        await EditAsync(window, member, new string('x', count: 200), cancellationToken);
        window.Select(Comments);
        var isCut = IsCut(window.FindListRow(Comments), member.Text!);

        // Act
        window.Press(PhysicalKey.F2);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isCut).IsTrue();
            await Assert.That(window.FindListRow(Comments).FindVisible<TextBox>().Single().Text).IsEqualTo(member.Text);
        }
    }

    [Test]
    public async Task PressEscape_FieldAfterDoubleClick_ReturnsPreviousValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);
        var previousText = member.Text;
        window.Click(window.FindListRow(Height));

        // Act
        window.Click(window.FindListRow(Height));
        var editor = member.Editor;
        window.KeyTextInput("2750");
        window.Press(PhysicalKey.Escape);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(editor?.Text).IsEqualTo("2750");
            await Assert.That(member.Editor).IsNull();
            await Assert.That(member.Text).IsEqualTo(previousText);
            await Assert.That(desktop.Requests!.Count("editing/write")).IsEqualTo(0);
            await Assert.That(window.FindListRow(Height).IsFocused).IsTrue();
            await Assert.That(window.Inspector.CurrentStep).IsTypeOf<MembersStep>().Because("the key cancels only the change");
        }
    }

    [Test]
    public async Task PressEnter_RejectedText_ShowsReasonUnderField(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);
        window.Select(Height);
        var height = window.FindListRow(Height).Bounds.Height;

        // Act
        window.Press(PhysicalKey.F2);
        var editedHeight = window.FindListRow(Height).Bounds.Height;
        window.KeyTextInput("high");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member.Editor is { HasErrors: true }, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindListRow(Height).FindVisible<TextBlock>().Select(static text => text.VisibleText)).Contains($"\"high\" is not a valid value of \"{Height}\".");
            await Assert.That(window.FindListRow(Height).Bounds.Height).IsGreaterThan(editedHeight);
            await Assert.That(editedHeight).IsEqualTo(height).Because("the field has the height of the row");
            await Assert.That(window.Inspector.ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task PressEnter_OpenDialog_ShowsOneMessageUntilWriting(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);
        window.Select(Height);
        window.Press(PhysicalKey.F2);
        window.KeyTextInput("3000");
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => window.FindVisible<InfoBar>().Any(), cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => member.Editor is null && !window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
            await Assert.That(member.Text).IsEqualTo("3000 mm");
            await Assert.That(desktop.Requests!.Count("editing/write")).IsEqualTo(1);
        }
    }

    [Test]
    public async Task PressF2_Enumeration_OffersNames(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var member = window.GetMember("CrossSection");

        // The names open inside the window of a test, and a row at the edge of the list scrolls together with them
        window.Inspector.CurrentStep!.SearchText = member.Name;
        window.Select(member.Name);

        // Act
        window.Press(PhysicalKey.F2);
        var options = window.FindListRow(member.Name).FindVisible<ComboBox>().Single();
        var isOpen = options.IsDropDownOpen;
        var names = options.Items.Cast<string>().ToArray();
        window.Press(PhysicalKey.ArrowDown);
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member.Editor is null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isOpen).IsTrue();
            await Assert.That(names).IsEquivalentTo(member.Member.Options!);
            await Assert.That(member.PreviousText).IsNotNull();
            await Assert.That(desktop.Requests!.Count("editing/write")).IsEqualTo(1);
        }
    }

    [Test]
    public async Task RestoreValue_ChangedValue_WritesOriginalValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Comments);
        foreach (var text in new[] { "Demolish", "Renovate" })
        {
            await EditAsync(window, member, text, cancellationToken);
        }

        // Act
        await window.Inspector.RestoreValueCommand.ExecuteAsync(member);

        // Assert
        await Assert.That(member.Member.EditedText).IsEqualTo(string.Empty);
        await Assert.That(member.CanRestore).IsFalse();
    }

    [Test]
    public async Task EditValue_ImperialUnits_ReadsNumberInVisibleUnits(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { UnitSystem = UnitSystem.Imperial });
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);

        // Act
        await EditAsync(window, member, "10", cancellationToken);

        // Assert
        await Assert.That(member.Text).IsEqualTo("10' - 0\"");
    }

    [Test]
    public async Task EditValue_TenDoorsInList_IsOneUndoStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var doors = desktop.Addin.Revit.Session.Document!.GetElements("Doors").Take(10).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(doors.Length, cancellationToken);
        var row = window.Comparison.Rows.OfType<ComparedRow>().First(static row => row.Name == "Mark");
        var transactions = new List<ModelTransaction>();
        desktop.Addin.Revit.TransactionCommitted += (_, transaction) => transactions.Add(transaction);

        // Act
        await window.Inspector.EditValueCommand.ExecuteAsync(row);
        var placeholder = row.Editor!.Placeholder;
        row.Editor.Text = "D";
        await row.Editor.CommitAsync();
        var isCommon = !row.Values.IsDifferent;
        desktop.Addin.Revit.Undo();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(placeholder).IsEqualTo("10 unique values");
            await Assert.That(isCommon).IsTrue();
            await Assert.That(transactions).Count().IsEqualTo(2).Because("Undo returns all values in one step");
            await Assert.That(doors).All(static door => door.Mark == door.OriginalMark);
        }
    }

    [Test]
    public async Task EditValue_RejectedForSet_ShowsReasonAndPreviousValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        var row = window.Comparison.Rows.OfType<ComparedRow>().First(static row => row.Name == "Mark");
        desktop.Addin.Revit.ShouldRejectTransactions = true;

        // Act
        await window.Inspector.EditValueCommand.ExecuteAsync(row);
        row.Editor!.Text = "W";
        await row.Editor.CommitAsync();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(row.Editor.HasErrors).IsTrue();
            await Assert.That(desktop.Walls.Take(3)).All(static wall => wall.Mark == wall.OriginalMark);
        }
    }

    [Test]
    public async Task PressF2_SelectedRowsOfTable_WritesOnlyToThem(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(5).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        window.Resize(width: 1400, height: 860);
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        ConnectedDesktop.Settle();
        window.ShowColumn(Height);
        window.Click(window.GetCells(Height)[1]);
        window.Click(window.GetCells(Height)[0], RawInputModifiers.Control);

        // Act
        window.Press(PhysicalKey.F2);
        var editors = window.FindVisible<ValueEditorView>().Count();
        window.KeyTextInput("2750");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => window.Comparison.Table.EditedRow is null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(editors).IsEqualTo(1);
            await Assert.That(window.GetCells(Height).Count(static cell => cell.Value!.Text == "2750 mm")).IsEqualTo(2);
            await Assert.That(desktop.Requests!.Count("editing/write")).IsEqualTo(1);
        }
    }

    private static async Task<MainWindow> OpenParametersAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 1000);
        await window.OpenParametersAsync(cancellationToken);

        return window;
    }

    private static bool IsCut(Control row, string value)
    {
        return row.FindVisible<TextBlock>().Single(text => text.VisibleText == value).TextLayout.TextLines[0].HasCollapsed;
    }

    private static async Task EditAsync(MainWindow window, MemberRow member, string text, CancellationToken cancellationToken)
    {
        await window.Inspector.EditValueCommand.ExecuteAsync(member);
        member.Editor!.Text = text;
        await member.Editor.CommitAsync();
    }
}
