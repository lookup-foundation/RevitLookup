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

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.Sections.RevitIni.Entries;
using RevitLookup.Desktop.Sections.RevitIni.Format;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Sections.RevitIni;

/// <summary>
///     Represents the section with the entries of <c>Revit.ini</c>.
/// </summary>
internal sealed partial class RevitIniViewModel : SectionViewModel, IDisposable
{
    private readonly RevitIniEditor _editor;
    private readonly ILogger<RevitIniViewModel> _logger;
    private IReadOnlyList<EntryRow> _entries = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitIniViewModel" /> class.
    /// </summary>
    /// <param name="editor">The file.</param>
    /// <param name="session">The session with the version of Revit.</param>
    /// <param name="logger">The logger of the failures.</param>
    public RevitIniViewModel(RevitIniEditor editor, RevitSession session, ILogger<RevitIniViewModel> logger) : base(Section.RevitIni)
    {
        _editor = editor;
        _logger = logger;
        _editor.EntriesChanged += OnEntriesChanged;

        HelpAddress = new Uri($"https://help.autodesk.com/view/RVT/{session.RevitVersion}/ENU/?guid=GUID-9ECD669E-81D3-43E5-9970-9FA1C38E8507");
        SelectedFilter = SectionFilters[0];
    }

    /// <summary>
    ///     Gets the path of the file.
    /// </summary>
    public string FilePath => _editor.FilePath;

    /// <summary>
    ///     Gets a value indicating whether the add-in returned the path of the file.
    /// </summary>
    public bool HasFilePath => FilePath.Length > 0;

    /// <summary>
    ///     Gets the address of the page where Autodesk describes the entries.
    /// </summary>
    public Uri HelpAddress { get; }

    /// <summary>
    ///     Gets or sets the text of the search.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets the sections with the number of their entries.
    /// </summary>
    /// <remarks>The first one shows all sections.</remarks>
    public ObservableCollection<IniSectionFilter> SectionFilters { get; } = [new("All sections", section: null)];

    /// <summary>
    ///     Gets or sets the visible section.
    /// </summary>
    [ObservableProperty]
    public partial IniSectionFilter? SelectedFilter { get; set; }

    /// <summary>
    ///     Gets or sets the index of the <see cref="ShownEntries" /> value.
    /// </summary>
    [ObservableProperty]
    public partial int ShownIndex { get; set; }

    /// <summary>
    ///     Gets the visible entries.
    /// </summary>
    /// <remarks>The row of a changed entry is visible until a filter changes.</remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<EntryRow> Rows { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the selected entry.
    /// </summary>
    [ObservableProperty]
    public partial EntryRow? SelectedRow { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the filters hide every entry.
    /// </summary>
    public bool IsEmpty => ReadError is null && _entries.Count > 0 && Rows.Count == 0;

    /// <summary>
    ///     Gets a value indicating whether the file differs from its state before the session.
    /// </summary>
    public bool HasChanges => _editor.ChangeCount > 0;

    /// <summary>
    ///     Gets the text about the changes that wait for a restart of Revit.
    /// </summary>
    public string ChangesText => $"Restart Revit to apply {(_editor.ChangeCount == 1 ? "1 change" : $"{_editor.ChangeCount} changes")}. A copy of the original file is in the same folder.";

    /// <summary>
    ///     Gets the reason why the table is not available, or <see langword="null" /> if the file is readable.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial string? ReadError { get; private set; }

    /// <summary>
    ///     Gets the reason why the last change is not in the file, or <see langword="null" /> after a successful change.
    /// </summary>
    [ObservableProperty]
    public partial string? ChangeError { get; private set; }

    /// <summary>
    ///     Gets the form that is open.
    /// </summary>
    [ObservableProperty]
    public partial EntryForm? Form { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _editor.EntriesChanged -= OnEntriesChanged;
    }

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        var section = (RevitIniViewModel)source;

        ShowEntries();
        SelectedFilter = SectionFilters.FirstOrDefault(filter => filter.Section == section.SelectedFilter?.Section) ?? SectionFilters[0];
        ShownIndex = section.ShownIndex;
        SearchText = section.SearchText;
        SelectedRow = Rows.FirstOrDefault(row => row.State.Key == section.SelectedRow?.State.Key);
    }

    /// <summary>
    ///     Changes the value of an entry and enables it.
    /// </summary>
    /// <param name="row">The entry.</param>
    /// <param name="value">The value.</param>
    public void SetValue(EntryRow row, string value)
    {
        if (value != row.State.Value)
        {
            Change(() => _editor.Set(new IniEntry(row.State.Key, value, IsEnabled: true)));
        }
    }

    /// <summary>
    ///     Enables or disables entries.
    /// </summary>
    /// <param name="rows">The entries.</param>
    /// <param name="isEnabled"><see langword="true" /> to let Revit read the entries; otherwise, <see langword="false" />.</param>
    public void SetIsEnabled(IReadOnlyCollection<EntryRow> rows, bool isEnabled)
    {
        Change(() => _editor.Set([..rows.Where(row => row.State.IsEnabled != isEnabled).Select(row => new IniEntry(row.State.Key, row.State.Value, isEnabled))]));
    }

    /// <summary>
    ///     Reverts entries to their default values.
    /// </summary>
    /// <param name="rows">The entries. An entry with an unknown default value is the same after the call.</param>
    public void RevertToDefault(IReadOnlyCollection<EntryRow> rows)
    {
        Change(() => _editor.Set([..rows.Where(static row => row.State.CanRevertToDefault).Select(static row => new IniEntry(row.State.Key, row.State.DefaultValue!, IsEnabled: true))]));
    }

    /// <summary>
    ///     Removes entries from the file.
    /// </summary>
    /// <param name="rows">The entries. An entry with a default value remains in the table.</param>
    public void Delete(IReadOnlyCollection<EntryRow> rows)
    {
        Change(() => _editor.Remove([..rows.Where(static row => row.State.IsInFile).Select(static row => row.State.Key)]));
    }

    /// <summary>
    ///     Opens the form.
    /// </summary>
    /// <param name="row">The entry that the form changes, or <see langword="null" /> for a new one in the visible section.</param>
    public void OpenForm(EntryRow? row)
    {
        var sectionNames = SectionFilters.Select(static filter => filter.Section).Where(static section => !string.IsNullOrEmpty(section)).OfType<string>().ToArray();

        Form = new EntryForm(_editor, row?.State, sectionNames);
        if (row is null)
        {
            Form.Section = SelectedFilter?.Section ?? SelectedRow?.State.Key.Section ?? string.Empty;
        }
    }

    /// <summary>
    ///     Saves the entry of the form and selects it.
    /// </summary>
    /// <returns><see langword="true" /> if the file contains the entry; otherwise, <see langword="false" />. The form shows the reason.</returns>
    public bool TrySaveForm()
    {
        try
        {
            var key = Form!.Save();
            var row = _entries.First(entry => entry.State.Key == key);
            if (!Rows.Contains(row))
            {
                ClearFilters();
            }

            SelectedRow = row;
            ChangeError = null;

            return true;
        }
        catch (IniFileException exception)
        {
            Form!.SaveError = exception.Message;

            return false;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            await _editor.LoadAsync();
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException or ObjectDisposedException)
        {
            return;
        }
        catch (RemoteRpcException exception)
        {
            LogLoadingFailed(_logger, exception);
            ReadError = exception.UserMessage;

            return;
        }

        try
        {
            _editor.Refresh();
            ReadError = null;
        }
        catch (IniFileException exception)
        {
            ReadError = exception.Message;
        }

        ChangeError = null;
        ShowEntries();
        OnPropertyChanged(nameof(FilePath));
        OnPropertyChanged(nameof(HasFilePath));
    }

    [RelayCommand]
    private void Undo()
    {
        Change(_editor.Undo);
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedFilter = SectionFilters[0];
        ShownIndex = (int)ShownEntries.All;
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters([]);
    }

    partial void OnSelectedFilterChanged(IniSectionFilter? value)
    {
        ApplyFilters([]);
    }

    partial void OnShownIndexChanged(int value)
    {
        ApplyFilters([]);
    }

    private void OnEntriesChanged(object? sender, EventArgs eventArgs)
    {
        ShowEntries();
    }

    private void Change(Action change)
    {
        try
        {
            change();
            ChangeError = null;
        }
        catch (IniFileException exception)
        {
            ChangeError = exception.Message;
        }
    }

    private void ShowEntries()
    {
        var rows = _entries.ToDictionary(static row => row.State.Key);
        var entries = new List<EntryRow>();
        foreach (var (key, state) in _editor.GetEntries().OrderBy(static entry => entry.Key.Section, StringComparer.OrdinalIgnoreCase).ThenBy(static entry => entry.Key.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (rows.TryGetValue(key, out var row))
            {
                row.State = state;
            }

            entries.Add(row ?? new EntryRow(state));
        }

        var visibleRows = Rows.ToHashSet();
        _entries = entries;
        ShowSectionFilters();
        ApplyFilters(visibleRows);

        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(ChangesText));
    }

    private void ShowSectionFilters()
    {
        var counts = _entries.CountBy(static row => row.State.Key.Section, StringComparer.OrdinalIgnoreCase).ToDictionary(StringComparer.OrdinalIgnoreCase);
        foreach (var filter in SectionFilters.Skip(1).Where(filter => !counts.ContainsKey(filter.Section!)).ToArray())
        {
            SectionFilters.Remove(filter);
        }

        SelectedFilter ??= SectionFilters[0];
        SectionFilters[0].Count = _entries.Count;

        var index = 1;
        foreach (var (section, count) in counts.OrderBy(static section => section.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (index == SectionFilters.Count || !section.Equals(SectionFilters[index].Section, StringComparison.OrdinalIgnoreCase))
            {
                SectionFilters.Insert(index, new IniSectionFilter(section is "" ? "Before the first section" : section, section));
            }

            SectionFilters[index].Count = count;
            index++;
        }
    }

    private void ApplyFilters(HashSet<EntryRow> visibleRows)
    {
        EntryRow[] rows = [.._entries.Where(row => visibleRows.Contains(row) || IsShown(row))];
        if (rows.SequenceEqual(Rows))
        {
            return;
        }

        var selectedRow = SelectedRow;
        Rows = rows;
        SelectedRow = selectedRow is not null && rows.Contains(selectedRow) ? selectedRow : null;
    }

    private bool IsShown(EntryRow row)
    {
        var isShown = (ShownEntries)ShownIndex switch
        {
            ShownEntries.Enabled => row.State.IsEnabled,
            ShownEntries.Modified => row.State.IsModified,
            _ => true
        };

        return isShown && (SelectedFilter?.Section is not { } section || row.State.Key.Section.Equals(section, StringComparison.OrdinalIgnoreCase)) && row.Matches(SearchText.Trim());
    }

    [LoggerMessage(LogLevel.Warning, "The add-in returned no paths of the settings")]
    private static partial void LogLoadingFailed(ILogger logger, Exception exception);
}
