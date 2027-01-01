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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Parameters;
using RevitLookup.Playground.Revit.Model.Sessions;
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
    public async Task Hover_PreviousValue_ShowsCompleteText(CancellationToken cancellationToken)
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
        var bounds = window.GetBounds(badge);

        // Act
        window.MouseMove(bounds.Center);
        ConnectedDesktop.RunJobs();

        // Assert
        var target = (Visual)window.InputHitTest(bounds.Center)!;

        using (Assert.Multiple())
        {
            await Assert.That(badge.FindVisible<TextBlock>().Single().Text).IsEqualTo($"Previous: {previousText}");
            await Assert.That(window.FindListRow(Height).FindVisible<Button>().Count()).IsEqualTo(2).Because("the pointer shows the buttons of the row");
            await Assert.That(target.GetSelfAndVisualAncestors().OfType<Control>().Select(ToolTip.GetTip).First(static tip => tip is not null)).IsEqualTo($"Previous value: {previousText}");
        }
    }

    [Test]
    public async Task PressF2_LongValue_ContainsCompleteValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Comments);
        await EditAsync(window, member, new string('x', count: 200));
        window.Select(Comments);

        // Act
        window.Press(PhysicalKey.F2);

        // Assert
        await Assert.That(window.FindListRow(Comments).FindVisible<TextBox>().Single().Text).IsEqualTo(member.Text);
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
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    public async Task PressKey_TextInField_ActsOnlyOnText(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(3).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        window.Resize(width: 1400, height: 1000);
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        window.Inspector.Comparison.Layout = layout;
        ConnectedDesktop.RunJobs();
        if (layout is ComparisonLayout.Table)
        {
            window.ShowColumn(Height);
            window.Click(window.GetCells(Height)[0]);
        }
        else
        {
            window.Inspector.CurrentStep!.SearchText = Height;
            window.Select(Height);
        }

        var step = window.Comparison;
        window.Press(PhysicalKey.F2);
        window.KeyTextInput("2750");
        window.Press(PhysicalKey.A, RawInputModifiers.Control);
        var field = window.FindVisible<ValueEditorView>().Single().FindVisible<TextBox>().Single();

        // Act
        var copiedText = await window.CopyAsync(() => window.Press(PhysicalKey.C, RawInputModifiers.Control), cancellationToken);
        window.Press(PhysicalKey.Delete);
        var textAfterDelete = field.Text;
        window.KeyTextInput("2800");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => !window.FindVisible<ValueEditorView>().Any(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(copiedText).IsEqualTo("2750");
            await Assert.That(textAfterDelete).IsNullOrEmpty();
            await Assert.That(window.Inspector.DeleteCommand.ExecutionTask is null).IsTrue();
            await Assert.That(window.Inspector.CurrentStep).IsSameReferenceAs(step);
            await Assert.That(desktop.Requests!.Count("editing/write")).IsEqualTo(1);
        }
    }

    [Test]
    public async Task PressEnter_RejectedText_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);
        window.Select(Height);

        // Act
        window.Press(PhysicalKey.F2);
        window.KeyTextInput("high");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => member.Editor is { HasErrors: true }, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindListRow(Height).FindVisible<TextBlock>().Select(static text => text.VisibleText)).Contains("The text is not a number with a unit.");
            await Assert.That(window.Inspector.Runner.ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task PressEnter_OpenDialog_ShowsOneMessageUntilWriting(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);
        window.Select(Height);
        window.Press(PhysicalKey.F2);
        window.KeyTextInput("3000");
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Press(PhysicalKey.Enter);
        await desktop.ReportWaitAsync(cancellationToken);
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
            await EditAsync(window, member, text);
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
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { UnitSystem = QuantityUnitSystem.Imperial });
        var window = await OpenParametersAsync(desktop, cancellationToken);
        var member = window.GetMember(Height);

        // Act
        await EditAsync(window, member, "10");

        // Assert
        await Assert.That(member.Text).IsEqualTo("10' - 0\"");
    }

    [Test]
    public async Task EditValue_TenDoorsInList_IsOneUndoStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var doors = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(10).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(doors.Length, cancellationToken);
        var row = window.Comparison.Rows.OfType<ComparedMemberRow>().First(static row => row.Name == "Mark");
        var transactions = new List<ModelTransaction>();
        desktop.Addin.Revit.TransactionCommitted += (_, eventArgs) => transactions.Add(eventArgs.Transaction);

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
    public async Task RestoreValue_Set_WritesOriginalValueOfEachObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var doors = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(3).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, doors);
        await window.WaitForSetAsync(doors.Length, cancellationToken);
        window.Inspector.Comparison.HasCommonValues = false;
        var row = window.Comparison.Rows.OfType<ComparedMemberRow>().First(static row => row.Name == "Mark");
        await window.Inspector.EditValueCommand.ExecuteAsync(row);
        row.Editor!.Text = "D";
        await row.Editor.CommitAsync();
        var isVisibleWithCommonValue = window.Comparison.Rows.Contains(row);
        var canRestoreAfterChange = row.CanRestore;

        // Act
        await window.Inspector.RestoreValueCommand.ExecuteAsync(row);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisibleWithCommonValue).IsFalse().Because("the list contains only the members with different values");
            await Assert.That(window.Comparison.Rows).Contains(row);
            await Assert.That(doors).All(static door => door.Mark == door.OriginalMark);
            await Assert.That(canRestoreAfterChange).IsTrue();
            await Assert.That(row.CanRestore).IsFalse();
        }
    }

    [Test]
    [Arguments(1, "D")]
    [Arguments(2, "")]
    public async Task EditValue_Set_ShowsOnlyCommonValueInField(int valueCount, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(2).ToArray();
        desktop.Change(walls[0], SampleParameter.MarkKey, "D");
        desktop.Change(walls[1], SampleParameter.MarkKey, valueCount == 1 ? "D" : "E");
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        window.Inspector.Comparison.HasCommonValues = true;
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        var row = window.Comparison.Rows.OfType<ComparedMemberRow>().First(static row => row.Name == "Mark");

        // Act
        await window.Inspector.EditValueCommand.ExecuteAsync(row);

        // Assert
        await Assert.That(row.Editor!.Text ?? string.Empty).IsEqualTo(expectedText);
    }

    [Test]
    public async Task EditValue_RejectedForSet_ShowsReasonAndPreviousValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        var row = window.Comparison.Rows.OfType<ComparedMemberRow>().First(static row => row.Name == "Mark");
        desktop.Addin.Revit.Settings = new EmulatorSettings { ShouldRejectTransactions = true };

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
    public async Task EditValue_RejectedInTable_ShowsReasonInMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        ConnectedDesktop.RunJobs();
        window.ShowColumn(Height);
        window.Click(window.GetCells(Height)[0]);

        // Act
        window.Press(PhysicalKey.F2);
        window.KeyTextInput("high");
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => window.Inspector.Runner.ErrorMessage is not null, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Runner.ErrorMessage).IsEqualTo("The text is not a number with a unit.");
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
        ConnectedDesktop.RunJobs();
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

    private static async Task<LookupWindow> OpenParametersAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 1000);
        await window.OpenParametersAsync(cancellationToken);

        return window;
    }

    private static async Task EditAsync(LookupWindow window, MemberRow member, string text)
    {
        await window.Inspector.EditValueCommand.ExecuteAsync(member);
        member.Editor!.Text = text;
        await member.Editor.CommitAsync();
    }
}
