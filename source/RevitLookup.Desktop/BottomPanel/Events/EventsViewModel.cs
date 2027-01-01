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
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using RevitLookup.Desktop.BottomPanel.Events.Filters;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.BottomPanel.Events;

/// <summary>
///     Represents the list of the events in one window.
/// </summary>
internal sealed partial class EventsViewModel : ObservableObject, IDisposable
{
    private readonly ILogger<EventsViewModel> _logger;
    private readonly EventReader _reader;
    private readonly EventRecorder _recorder;
    private IReadOnlyList<EventRow> _visibleRows = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventsViewModel" /> class.
    /// </summary>
    /// <param name="recorder">The events of all windows.</param>
    /// <param name="reader">The reader of the arguments.</param>
    /// <param name="filter">The selection of the events that Revit reports.</param>
    /// <param name="arguments">The arguments of the selected event.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EventsViewModel(EventRecorder recorder, EventReader reader, EventFilterViewModel filter, EventArgumentsViewModel arguments, ILogger<EventsViewModel> logger)
    {
        _recorder = recorder;
        _reader = reader;
        _logger = logger;
        Filter = filter;
        Arguments = arguments;
        Rows = new ObservableCollection<EventRow>(recorder.Rows.Where(MatchesFilter));
        SelectedRow = Rows.FirstOrDefault();

        recorder.RowsChanged += OnRecorderRowsChanged;
        recorder.PropertyChanged += OnRecorderPropertyChanged;
        reader.RowsRead += OnReaderRowsRead;
        reader.Failed += OnReaderFailed;
        arguments.TargetsOpened += OnTargetsOpened;
    }

    /// <summary>
    ///     An event that is raised when a person opens the arguments of an event or one of their values.
    /// </summary>
    public event EventHandler<InspectorTargetsEventArgs>? TargetsOpened;

    /// <summary>
    ///     Gets the selection of the events that Revit reports.
    /// </summary>
    public EventFilterViewModel Filter { get; }

    /// <summary>
    ///     Gets the arguments of the selected event.
    /// </summary>
    public EventArgumentsViewModel Arguments { get; }

    /// <summary>
    ///     Gets the selected events that correspond to the search, from the newest to the oldest.
    /// </summary>
    [ObservableProperty]
    public partial ObservableCollection<EventRow> Rows { get; private set; }

    /// <summary>
    ///     Gets or sets the event whose arguments are visible.
    /// </summary>
    /// <remarks>In the order of time, the selection follows the newest event until a person selects another one.</remarks>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenArgumentsCommand))]
    public partial EventRow? SelectedRow { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the table shows the newest event first.
    /// </summary>
    public bool IsNewestFirst { get; set; } = true;

    /// <summary>
    ///     Gets or sets the text that filters the events by their names, methods, and arguments.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets a value indicating whether the search is open.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSearchOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the list receives the events of Revit.
    /// </summary>
    public bool IsRecording
    {
        get => _recorder.IsRecording;
        set => _recorder.IsRecording = value;
    }

    /// <summary>
    ///     Gets the message of the failure that ended the recording, or <see langword="null" /> if no recording failed.
    /// </summary>
    public string? ErrorMessage => _recorder.ErrorMessage;

    /// <summary>
    ///     Gets a value indicating whether the list has no events.
    /// </summary>
    public bool IsEmpty => Rows.Count == 0 && SearchText.Length == 0;

    /// <summary>
    ///     Gets a value indicating whether no event corresponds to the search.
    /// </summary>
    public bool HasNoMatches => Rows.Count == 0 && SearchText.Length > 0;

    /// <summary>
    ///     Reads the arguments of the events that became visible.
    /// </summary>
    /// <param name="rows">The visible events.</param>
    public void SetVisibleRows(IReadOnlyList<EventRow> rows)
    {
        if (!rows.SequenceEqual(_visibleRows))
        {
            _visibleRows = rows;
            ReadVisibleRows();
        }
    }

    /// <summary>
    ///     Attempts to close the search.
    /// </summary>
    /// <returns><see langword="true" /> if the search was open; otherwise, <see langword="false" />.</returns>
    public bool TryCancel()
    {
        if (!IsSearchOpen)
        {
            return false;
        }

        CloseSearch();

        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _recorder.RowsChanged -= OnRecorderRowsChanged;
        _recorder.PropertyChanged -= OnRecorderPropertyChanged;
        _reader.Stop();
    }

    [RelayCommand]
    private void Record()
    {
        IsRecording = true;
    }

    [RelayCommand]
    private void Clear()
    {
        _recorder.Clear();
    }

    [RelayCommand]
    private void OpenSearch()
    {
        IsSearchOpen = true;
    }

    [RelayCommand]
    private void CloseSearch()
    {
        SearchText = string.Empty;
        IsSearchOpen = false;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedRow))]
    private void OpenArguments()
    {
        TargetsOpened?.Invoke(this, new InspectorTargetsEventArgs([SelectedRow!.Target]));
    }

    private bool HasSelectedRow()
    {
        return SelectedRow is not null;
    }

    partial void OnSearchTextChanged(string value)
    {
        var selectedRow = SelectedRow;
        Rows = new ObservableCollection<EventRow>(_recorder.Rows.Where(MatchesFilter));
        SelectedRow = selectedRow is not null && Rows.Contains(selectedRow) ? selectedRow : Rows.FirstOrDefault();

        ReadRowsForSearch();
        NotifyEmpty();
    }

    partial void OnSelectedRowChanged(EventRow? value)
    {
        Arguments.Row = value;
        ReadVisibleRows();
    }

    private bool MatchesFilter(EventRow row)
    {
        return _recorder.IsSelected(row) && (SearchText.Length == 0 || Contains(row.Name) || Contains(row.Caller) || Contains(row.Text));
    }

    private bool Contains(string text)
    {
        return text.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase);
    }

    private void ReadVisibleRows()
    {
        _reader.SetVisibleRows(_visibleRows.Count > 0 && SelectedRow is { } selectedRow ? [.. _visibleRows.Union([selectedRow])] : _visibleRows);
    }

    private void ReadRowsForSearch()
    {
        _reader.SetQueue(SearchText.Length == 0 ? [] : _recorder.Rows.Where(row => row.IsUnread && _recorder.IsSelected(row)).ToArray());
    }

    /// <summary>
    ///     Adds and removes only the rows that changed, because the table preserves its position for the others.
    /// </summary>
    private void UpdateRows()
    {
        var isFollowing = SelectedRow is null || (IsNewestFirst && SelectedRow == Rows.FirstOrDefault());
        var position = 0;

        foreach (var row in _recorder.Rows.Where(MatchesFilter))
        {
            while (position < Rows.Count && Rows[position] != row && (Rows[position].IsRemoved || !MatchesFilter(Rows[position])))
            {
                Rows.RemoveAt(position);
            }

            if (position == Rows.Count || Rows[position] != row)
            {
                Rows.Insert(position, row);
            }

            position++;
        }

        if (position == 0)
        {
            Rows.Clear();
        }

        while (Rows.Count > position)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }

        if (isFollowing || SelectedRow is null || !Rows.Contains(SelectedRow))
        {
            SelectedRow = Rows.FirstOrDefault();
        }

        NotifyEmpty();
    }

    private void NotifyEmpty()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasNoMatches));
    }

    private void OnRecorderRowsChanged(object? sender, EventArgs eventArgs)
    {
        UpdateRows();

        if (SearchText.Length > 0)
        {
            ReadRowsForSearch();
        }
    }

    private void OnRecorderPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(EventRecorder.IsRecording) or nameof(EventRecorder.ErrorMessage))
        {
            OnPropertyChanged(eventArgs.PropertyName);
        }
    }

    private void OnReaderRowsRead(object? sender, EventArgs eventArgs)
    {
        if (SearchText.Length > 0)
        {
            UpdateRows();
        }
    }

    private void OnReaderFailed(object? sender, RequestFailedEventArgs eventArgs)
    {
        LogReadFailed(_logger, eventArgs.Exception);
    }

    private void OnTargetsOpened(object? sender, InspectorTargetsEventArgs eventArgs)
    {
        TargetsOpened?.Invoke(this, eventArgs);
    }

    [LoggerMessage(LogLevel.Warning, "Revit returned no arguments of the events")]
    private static partial void LogReadFailed(ILogger logger, Exception exception);
}
