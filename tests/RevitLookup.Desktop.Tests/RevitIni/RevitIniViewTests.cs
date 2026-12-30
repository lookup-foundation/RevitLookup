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

using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.RevitIni;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.RevitIni;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RevitIniViewTests
{
    [Test]
    public async Task Cell_EnterAfterText_WritesValueAndShowsPreviousOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        BeginEdit(window, "BackgroundColor");

        // Act
        window.KeyTextInput("1");
        window.Press(PhysicalKey.Enter);

        // Assert
        await Assert.That(FindRow(window, "BackgroundColor").State).Member(static state => state.Value, static value => value.IsEqualTo("1")).And.Member(static state => state.Note!.Text, static note => note.IsEqualTo("Previous: 0"));
        await Assert.That(await ReadLinesAsync(window, cancellationToken)).Contains("BackgroundColor=1");
        await Assert.That(window.FindVisible<InfoBar>().Single().Message).IsEqualTo("Restart Revit to apply 1 change. A copy of the original file is in the same folder.");
    }

    [Test]
    public async Task Cell_EscapeAfterText_ReturnsPreviousText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var content = await File.ReadAllBytesAsync(GetViewModel(window).FilePath, cancellationToken);
        BeginEdit(window, "BackgroundColor");

        // Act
        window.KeyTextInput("1");
        window.Press(PhysicalKey.Escape);

        // Assert
        await Assert.That(FindRow(window, "BackgroundColor").State.Value).IsEqualTo("0");
        await Assert.That(window.FindVisible<TextBlock>().Where(text => text.DataContext == FindRow(window, "BackgroundColor")).Select(static text => text.Text)).Contains("0");
        await Assert.That(await File.ReadAllBytesAsync(GetViewModel(window).FilePath, cancellationToken)).IsEquivalentTo(content, CollectionOrdering.Matching);
        await Assert.That(window.IsVisible).IsTrue();
    }

    [Test]
    public async Task Cell_ValueOfDisabledEntry_TurnsEntryOn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        BeginEdit(window, "ViewCubeSize");

        // Act
        window.KeyTextInput("2");
        window.Press(PhysicalKey.Enter);

        // Assert
        await Assert.That(FindRow(window, "ViewCubeSize").State.IsEnabled).IsTrue();
        await Assert.That(FindCheckBox(window, "ViewCubeSize").IsChecked).IsTrue();
        await Assert.That(await ReadLinesAsync(window, cancellationToken)).Contains("ViewCubeSize=2");
    }

    [Test]
    public async Task CheckBox_Click_DisablesLine(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);

        // Act
        Click(window, FindCheckBox(window, "BackgroundColor"));

        // Assert
        await Assert.That(FindRow(window, "BackgroundColor").State).Member(static state => state.IsEnabled, static isEnabled => isEnabled.IsFalse()).And.Member(static state => state.Note!.Text, static note => note.IsEqualTo("Previous: enabled"));
        await Assert.That(await ReadLinesAsync(window, cancellationToken)).Contains(";BackgroundColor=0");
    }

    [Test]
    public async Task CheckBox_ReadOnlyFile_ReturnsAndShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var checkBox = FindCheckBox(window, "BackgroundColor");
        var filePath = GetViewModel(window).FilePath;
        File.SetAttributes(filePath, FileAttributes.ReadOnly);

        // Act
        Click(window, checkBox);
        var isCheckedAfterFailure = checkBox.IsChecked;
        var message = window.FindVisible<InfoBar>().Single();

        // Assert
        await Assert.That(isCheckedAfterFailure).IsTrue();
        await Assert.That(message.Severity).IsEqualTo(InfoBarSeverity.Error);
        await Assert.That(message.Message).StartsWith("Revit.ini is read-only.");

        // Act
        File.SetAttributes(filePath, FileAttributes.Normal);
        Click(window, checkBox);

        // Assert
        await Assert.That(checkBox.IsChecked).IsFalse();
        await Assert.That(window.FindVisible<InfoBar>().Single().Severity).IsEqualTo(InfoBarSeverity.Informational);
    }

    [Test]
    public async Task Switch_EnabledAndModified_FiltersEntries(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        var allRows = viewModel.Rows;
        var switches = window.FindVisible<SegmentedItem>().ToArray();

        // Act
        Click(window, switches[1]);
        var enabledRows = viewModel.Rows;
        Click(window, switches[2]);
        var modifiedRows = viewModel.Rows;

        // Assert
        await Assert.That(enabledRows).IsEquivalentTo(allRows.Where(static row => row.State.IsEnabled));
        await Assert.That(modifiedRows).IsEquivalentTo(allRows.Where(static row => row.State.IsEnabled && row.State.Value != row.State.DefaultValue));
        await Assert.That(modifiedRows.Count).IsBetween(1, enabledRows.Count - 1);
    }

    [Test]
    public async Task Switch_RevertedEntry_ShowsRowUntilNextFilter(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        viewModel.ShownIndex = (int)ShownEntries.Modified;
        var row = FindRow(window, "BackgroundColor");

        // Act
        viewModel.RevertToDefault([row]);
        ConnectedDesktop.Settle();
        var rowsAfterChange = viewModel.Rows;
        viewModel.ShownIndex = (int)ShownEntries.Enabled;
        viewModel.ShownIndex = (int)ShownEntries.Modified;

        // Assert
        await Assert.That(row.State.Value).IsEqualTo(row.State.DefaultValue);
        await Assert.That(rowsAfterChange).Contains(row);
        await Assert.That(viewModel.Rows).DoesNotContain(row);
    }

    [Test]
    public async Task Filter_SectionAndSearch_ShowsMatches(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        var filter = viewModel.SectionFilters.Single(static filter => filter.Section == "Colors");

        // Act
        window.FindVisible<ComboBox>().Single().SelectedItem = filter;
        ConnectedDesktop.Settle();
        var sectionRows = viewModel.Rows;
        window.Press(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("background");
        ConnectedDesktop.Settle();
        var foundRows = viewModel.Rows;
        window.KeyTextInput(" missing");
        ConnectedDesktop.Settle();
        var emptyState = window.FindVisible<EmptyState>().Single();
        Click(window, window.FindVisible<Button>().Single(static button => button.Content is "Clear Search"));

        // Assert
        await Assert.That(sectionRows.Select(static row => row.State.Key.Section).Distinct()).IsEquivalentTo(["Colors"]);
        await Assert.That(sectionRows.Count).IsEqualTo(filter.Count);
        await Assert.That(foundRows.Select(static row => row.State.Key.Name)).IsEquivalentTo(["BackgroundColor"]);
        await Assert.That(emptyState.Header).IsEqualTo("No entries found");
        await Assert.That(viewModel.Rows.Count).IsEqualTo(viewModel.SectionFilters[0].Count);
    }

    [Test]
    public async Task Form_ExistingSectionAndName_ShowsConflict(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var form = OpenForm(window);

        // Act
        FindBox(form, "Section").Text = "colors";
        FindBox(form, "Name").Text = "backgroundcolor ";
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(ReadTexts(form)).Contains("This entry already exists. Change its value in the table.");
        await Assert.That(FindSaveButton(form).IsEffectivelyEnabled).IsFalse();
    }

    [Test]
    [Arguments("", "Name", null)]
    [Arguments("Graphics", " ", null)]
    [Arguments("Graph[ics", "Name", "Remove the characters [ and ] from the section.")]
    [Arguments("Graphics", "Name=1", "Remove the characters = ; [ from the name.")]
    [Arguments("Graphics", ";Name", "Remove the characters = ; [ from the name.")]
    public async Task Form_UnsuitableText_BlocksSaving(string section, string name, string? message, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        GetViewModel(window).OpenForm(row: null);
        var form = GetViewModel(window).Form!;

        // Act
        form.Section = section;
        form.Name = name;

        // Assert
        await Assert.That(form.CanSave).IsFalse();
        await Assert.That(form.Message).IsEqualTo(message);
    }

    [Test]
    public async Task Form_NewEntry_AddsAndSelectsVisibleRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        viewModel.SearchText = "ViewCube";
        var form = OpenForm(window);
        FindBox(form, "Section").Text = "Windows";
        FindBox(form, "Name").Text = "SampleOption";
        FindBox(form, "Value").Text = "1";
        ConnectedDesktop.Settle();

        // Act
        FindBox(form, "Value").Focus();
        window.Press(PhysicalKey.Enter);

        // Assert
        await Assert.That(viewModel.SelectedRow!.State).IsEqualTo(FindRow(window, "SampleOption").State);
        await Assert.That(viewModel.SelectedRow.State.Note).IsEqualTo(SettingNote.Added);
        await Assert.That(window.FindVisible<DataGridRow>().Select(static row => row.DataContext)).Contains(viewModel.SelectedRow);
        await Assert.That(FindNewEntryButton(window).Flyout!.IsOpen).IsFalse();
        await Assert.That(await ReadLinesAsync(window, cancellationToken)).Contains("SampleOption=1");
    }

    [Test]
    public async Task Form_ReadOnlyFile_ShowsReasonAndText(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var form = OpenForm(window);
        FindBox(form, "Section").Text = "Windows";
        FindBox(form, "Name").Text = "SampleOption";
        ConnectedDesktop.Settle();
        File.SetAttributes(GetViewModel(window).FilePath, FileAttributes.ReadOnly);

        // Act
        FindSaveButton(form).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(FindNewEntryButton(window).Flyout!.IsOpen).IsTrue();
        await Assert.That(ReadTexts(form)).Contains(static text => text is not null && text.StartsWith("Revit.ini is read-only.", StringComparison.Ordinal));
        await Assert.That(FindBox(form, "Name").Text).IsEqualTo("SampleOption");
    }

    [Test]
    public async Task Menu_Edit_RenamesEntry(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        viewModel.SelectedRow = FindRow(window, "DWGExportPath");
        ClickMenu(window, "Edit…");
        var form = GetForm(window);
        var texts = ReadTexts(form);

        // Act
        FindBox(form, "Name").Text = "DXFExportPath";
        FindSaveButton(form).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(texts).Contains("Edit Entry").And.Contains("Save");
        await Assert.That(viewModel.SelectedRow.State).Member(static state => state.Key.Name, static name => name.IsEqualTo("DXFExportPath")).And.Member(static state => state.Note!.Text, static note => note.IsEqualTo("Previous: Directories, DWGExportPath"));
        await Assert.That(await ReadLinesAsync(window, cancellationToken)).Contains(@"DXFExportPath=D:\Projects\Export").And.DoesNotContain(@"DWGExportPath=D:\Projects\Export");
    }

    [Test]
    public async Task Undo_SeveralChanges_ReturnsFileAndTable(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        var content = await File.ReadAllBytesAsync(viewModel.FilePath, cancellationToken);
        var states = viewModel.Rows.Select(static row => row.State).ToArray();
        viewModel.SetValue(FindRow(window, "BackgroundColor"), "1");
        viewModel.SetIsEnabled([FindRow(window, "SelectionColor")], isEnabled: false);
        viewModel.Delete([FindRow(window, "DWGExportPath")]);
        ConnectedDesktop.Settle();
        var message = window.FindVisible<InfoBar>().Single().Message;

        // Act
        Click(window, window.FindVisible<Button>().Single(static button => button.Content is "Undo"));

        // Assert
        await Assert.That(message).StartsWith("Restart Revit to apply 3 changes.");
        await Assert.That(await File.ReadAllBytesAsync(viewModel.FilePath, cancellationToken)).IsEquivalentTo(content, CollectionOrdering.Matching);
        await Assert.That(viewModel.Rows.Select(static row => row.State)).IsEquivalentTo(states, CollectionOrdering.Matching);
        await Assert.That(window.FindVisible<InfoBar>()).IsEmpty();
    }

    [Test]
    public async Task Buttons_SelectedRow_RevertToDefaultAndDelete(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        var row = FindRow(window, "BackgroundColor");
        viewModel.SelectedRow = row;
        ConnectedDesktop.Settle();

        // Act
        Click(window, FindRowButton(window, "Revert to Default"));
        var defaultState = row.State;
        Click(window, FindRowButton(window, "Delete the entry"));

        // Assert
        await Assert.That(defaultState).Member(static state => state.Value, static value => value.IsEqualTo("16777215")).And.Member(static state => state.IsEnabled, static isEnabled => isEnabled.IsTrue());
        await Assert.That(row.State).Member(static state => state.IsInFile, static isInFile => isInFile.IsFalse()).And.Member(static state => state.Value, static value => value.IsEqualTo("16777215"));
        await Assert.That((await ReadLinesAsync(window, cancellationToken)).Where(static line => line.Contains("BackgroundColor", StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    public async Task Window_ActivatedAfterChangeOfOtherProgram_ShowsChange(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);
        viewModel.SetValue(FindRow(window, "SelectionColor"), "1");
        var text = await File.ReadAllTextAsync(viewModel.FilePath, cancellationToken);
        await File.WriteAllTextAsync(viewModel.FilePath, text.Replace("BackgroundColor=0", "BackgroundColor=5", StringComparison.Ordinal), System.Text.Encoding.Unicode, cancellationToken);

        // Act
        Activate(window);
        var state = FindRow(window, "BackgroundColor").State;
        Click(window, window.FindVisible<Button>().Single(static button => button.Content is "Undo"));

        // Assert
        await Assert.That(state).Member(static state => state.Value, static value => value.IsEqualTo("5")).And.Member(static state => state.Note, static note => note.IsNull());
        await Assert.That(await ReadLinesAsync(window, cancellationToken)).Contains("BackgroundColor=5").And.DoesNotContain("SelectionColor=1");
    }

    [Test]
    public async Task Section_MissingFile_ShowsReasonUntilFileReturns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var filePath = GetViewModel(window).FilePath;
        File.Move(filePath, $"{filePath}.moved");

        // Act
        Activate(window);
        var description = window.FindVisible<EmptyState>().Single().Description;
        var hasTable = window.FindVisible<DataGrid>().Any();
        File.Move($"{filePath}.moved", filePath);
        Click(window, window.FindVisible<Button>().Single(static button => button.Content is "Try Again"));

        // Assert
        await Assert.That(description).IsEqualTo("Revit.ini is missing. Revit creates the file at its next start.");
        await Assert.That(hasTable).IsFalse();
        await Assert.That(window.FindVisible<DataGridRow>()).IsNotEmpty();
        await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
    }

    [Test]
    public async Task Menu_WithoutSelectedRow_HasOneDisabledCommandOfState(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var selectedRow = GetViewModel(window).SelectedRow;

        // Act
        var point = window.GetPlace(window.FindVisible<DataGridColumnHeader>().First()).Center;
        window.MouseDown(point, MouseButton.Right);
        window.MouseUp(point, MouseButton.Right);
        ConnectedDesktop.Settle();

        // Assert
        var items = window.FindVisible<MenuItem>().Where(static item => item.Header is "Enable" or "Disable").Select(static item => (item.Header, item.IsEffectivelyEnabled));
        await Assert.That(selectedRow).IsNull();
        await Assert.That(items).IsEquivalentTo([((object?)"Enable", false)]);
    }

    [Test]
    public async Task Menu_SelectedRows_CopiesLines(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var table = window.FindVisible<DataGrid>().Single();
        table.SelectedItems.Clear();
        table.SelectedItems.Add(FindRow(window, "ProjectPath"));
        table.SelectedItems.Add(FindRow(window, "BackgroundColor"));

        // Act
        ClickMenu(window, "Copy Line");

        // Assert
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo($@"BackgroundColor=0{Environment.NewLine}ProjectPath=D:\Projects");
    }

    [Test]
    public async Task OpenNewWindow_ChangeInFirstWindow_ShowsChangeInBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        GetViewModel(window).SearchText = "Color";
        window.FindVisible<DataGrid>().Single().Focus();
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await ConnectedDesktop.WaitAsync(() => desktop.Windows is [_, { IsVisible: true }], cancellationToken);
        ConnectedDesktop.Settle();
        var secondWindow = desktop.Windows[1];

        // Act
        GetViewModel(window).SetValue(FindRow(window, "BackgroundColor"), "1");
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(GetViewModel(secondWindow).Rows.Select(static row => row.State)).IsEquivalentTo(GetViewModel(window).Rows.Select(static row => row.State), CollectionOrdering.Matching);
        await Assert.That(FindRow(secondWindow, "BackgroundColor").State.Value).IsEqualTo("1");
        await Assert.That(secondWindow.FindVisible<InfoBar>()).HasSingleItem();
    }

    [Test]
    [Arguments("Enabled")]
    [Arguments("Section")]
    [Arguments("Name")]
    [Arguments("Value")]
    [Arguments("Default")]
    public async Task Table_HeaderClick_SortsEntries(string headerText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var column = window.FindVisible<DataGrid>().Single().Columns.Single(column => column.Header as string == headerText);
        var header = window.FindVisible<DataGridColumnHeader>().Single(header => header.Content as string == headerText);

        // Act
        Click(window, header);
        ConnectedDesktop.Settle();

        // Assert
        var rows = window.FindVisible<DataGridRow>().OrderBy(static row => row.Index).Select(static row => (EntryRow)row.DataContext!).ToArray();
        await Assert.That(rows).IsEquivalentTo(rows.Order(Comparer<EntryRow>.Create(column.CustomSortComparer.Compare)), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(800)]
    [Arguments(900)]
    [Arguments(1200)]
    public async Task Table_Width_FitsColumns(int width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var table = window.FindVisible<DataGrid>().Single();

        // Act
        window.Resize(width, 800);

        // Assert
        await Assert.That(table.Columns.Sum(static column => column.ActualWidth)).IsLessThanOrEqualTo(table.Bounds.Width);
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Section_Theme_HasReadableTexts(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(current => current with { Theme = theme });
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var viewModel = GetViewModel(window);

        // Act
        viewModel.SetValue(FindRow(window, "BackgroundColor"), "1");
        viewModel.SelectedRow = FindRow(window, "BackgroundColor");
        ConnectedDesktop.Settle();

        // The message draws its icon over a circle, which the measurement of the corner doesn't find
        var messageTexts = window.FindVisible<InfoBar>().Single().GetVisualDescendants().OfType<TextBlock>().Select(static text => text.Text).ToArray();
        var texts = TextContrast.Measure(window).Where(text => !text.IsIcon || !messageTexts.Contains(text.Text)).ToArray();

        // Assert
        await Assert.That(texts.Select(static text => text.Text)).Contains("Previous: 0");
        await Assert.That(texts.Where(static text => text.Ratio < (text.IsIcon ? 3 : 4.5))).IsEmpty();
    }

    [Test]
    public async Task Search_ScreenReader_ReadsName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);

        // Assert
        var searchBox = window.FindVisible<TextBox>().Single(static box => box.Name is "SearchBox");
        await Assert.That(ControlAutomationPeer.CreatePeerForElement(searchBox).GetName()).IsEqualTo("Search entries");
    }

    [Test]
    public async Task Refresh_ClosedConnection_ShowsNoRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var lifetime = desktop.GetService<IHostApplicationLifetime>();
        var viewModel = desktop.GetService<RevitIniViewModel>();
        desktop.CloseRevit();
        await ConnectedDesktop.WaitAsync(() => lifetime.ApplicationStopping.IsCancellationRequested, cancellationToken);

        // Act
        await viewModel.RefreshCommand.ExecuteAsync(null);

        // Assert
        await Assert.That(viewModel.Rows).IsEmpty();
    }

    private static async Task<MainWindow> OpenSectionAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(1200, 800);
        window.Open(Section.RevitIni);
        await ConnectedDesktop.WaitAsync(() => window.FindVisible<DataGridRow>().Any(), cancellationToken);

        return window;
    }

    private static RevitIniViewModel GetViewModel(MainWindow window)
    {
        return (RevitIniViewModel)window.GetVisualDescendants().OfType<RevitIniView>().Single().DataContext!;
    }

    private static EntryRow FindRow(MainWindow window, string name)
    {
        return GetViewModel(window).Rows.Single(row => row.State.Key.Name == name);
    }

    private static CheckBox FindCheckBox(MainWindow window, string name)
    {
        return window.FindVisible<CheckBox>().Single(checkBox => checkBox.DataContext is EntryRow row && row.State.Key.Name == name);
    }

    private static Button FindRowButton(MainWindow window, string toolTip)
    {
        return window.FindVisible<Button>().Single(button => ToolTip.GetTip(button) is string text && text == toolTip);
    }

    private static Button FindNewEntryButton(MainWindow window)
    {
        return window.FindVisible<Button>().Single(static button => button.Name is "NewEntryButton");
    }

    private static Control OpenForm(MainWindow window)
    {
        Click(window, FindNewEntryButton(window));

        return GetForm(window);
    }

    private static Control GetForm(MainWindow window)
    {
        return (Control)((Flyout)FindNewEntryButton(window).Flyout!).Content!;
    }

    private static TextBox FindBox(Control form, string name)
    {
        return form.GetVisualDescendants().OfType<TextBox>().Single(box => box.FindAncestorOfType<AutoCompleteBox>() is { } section ? name is "Section" && section.IsVisible : box.Name == $"Form{name}Box");
    }

    private static Button FindSaveButton(Control form)
    {
        return form.GetVisualDescendants().OfType<Button>().Single(static button => button.Classes.Contains("accent"));
    }

    private static string?[] ReadTexts(Control form)
    {
        return [..form.GetVisualDescendants().OfType<TextBlock>().Where(static text => text.IsEffectivelyVisible).Select(static text => text.Text)];
    }

    private static Task<string[]> ReadLinesAsync(MainWindow window, CancellationToken cancellationToken)
    {
        return File.ReadAllLinesAsync(GetViewModel(window).FilePath, cancellationToken);
    }

    private static void BeginEdit(MainWindow window, string name)
    {
        var value = window.FindVisible<TextBlock>().First(text => text.DataContext is EntryRow row && row.State.Key.Name == name && text.Text == row.State.Value && text.Parent is UniformGrid);
        Click(window, value);
        window.Press(PhysicalKey.F2);
    }

    private static void ClickMenu(MainWindow window, string header)
    {
        window.FindVisible<DataGrid>().Single().ContextMenu!.Items.OfType<MenuItem>().Single(item => item.Header as string == header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ConnectedDesktop.Settle();
    }

    private static void Click(MainWindow window, Control control)
    {
        var point = window.GetPlace(control).Center;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        ConnectedDesktop.Settle();
    }

    private static void Activate(MainWindow window)
    {
        window.Activate();
        ConnectedDesktop.Settle();
    }
}
