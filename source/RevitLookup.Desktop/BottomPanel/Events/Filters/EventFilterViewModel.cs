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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using StreamJsonRpc;

namespace RevitLookup.Desktop.BottomPanel.Events.Filters;

/// <summary>
///     Represents the selection of the events that Revit reports.
/// </summary>
internal sealed partial class EventFilterViewModel : ObservableObject, IDisposable
{
    private readonly ILogger<EventFilterViewModel> _logger;
    private readonly EventRecorder _recorder;
    private readonly SettingsFile<EventSettings> _settings;
    private IReadOnlyList<EventOption> _options = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventFilterViewModel" /> class.
    /// </summary>
    /// <param name="recorder">The recorder that knows the names of the events.</param>
    /// <param name="settings">The events that a person excluded.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EventFilterViewModel(EventRecorder recorder, SettingsFile<EventSettings> settings, ILogger<EventFilterViewModel> logger)
    {
        _recorder = recorder;
        _settings = settings;
        _logger = logger;

        settings.Changed += OnSettingsChanged;
    }

    /// <summary>
    ///     Gets or sets the text that filters the events by their names.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets the found events of each class.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyCanExecuteChangedFor(nameof(SelectAllCommand), nameof(SelectNoneCommand))]
    public partial IReadOnlyList<EventOptionGroup> Groups { get; private set; } = [];

    /// <summary>
    ///     Gets the text for the number of the selected events.
    /// </summary>
    [ObservableProperty]
    public partial string CountText { get; private set; } = string.Empty;

    /// <summary>
    ///     Gets the message of the last failed reading, or <see langword="null" /> after a successful one.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether no event corresponds to the search.
    /// </summary>
    public bool IsEmpty => _options.Count > 0 && Groups.Count == 0;

    /// <summary>
    ///     Gets a value indicating whether the selection differs from the one of a new installation.
    /// </summary>
    public bool IsChanged => !_settings.Current.IsDefault;

    private bool HasFoundEvents => Groups.Count > 0;

    /// <inheritdoc />
    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
    }

    /// <summary>
    ///     Reads the names of the events if they are unknown.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_options.Count > 0)
        {
            return;
        }

        try
        {
            var names = await _recorder.GetNamesAsync();

            _options = names.Select(name => new EventOption(name, Select)).ToArray();
            ShowSelection();
            Arrange();
            ErrorMessage = null;
        }
        catch (Exception exception) when (exception is ConnectionLostException or IOException or ObjectDisposedException or OperationCanceledException)
        {
        }
        catch (RemoteRpcException exception)
        {
            LogLoadFailed(_logger, exception);
            ErrorMessage = exception.UserMessage;
        }
    }

    [RelayCommand(CanExecute = nameof(HasFoundEvents))]
    private void SelectAll()
    {
        Select(GetFoundNames(), isSelected: true);
    }

    [RelayCommand(CanExecute = nameof(HasFoundEvents))]
    private void SelectNone()
    {
        Select(GetFoundNames(), isSelected: false);
    }

    [RelayCommand(CanExecute = nameof(IsChanged))]
    private void Reset()
    {
        _settings.Update(_ => new EventSettings());
    }

    partial void OnSearchTextChanged(string value)
    {
        Arrange();
    }

    private IEnumerable<string> GetFoundNames()
    {
        return Groups.SelectMany(group => group.Options).Select(option => option.Event.FullName).ToArray();
    }

    private void Select(EventName name, bool isSelected)
    {
        if (_settings.Current.ExcludedEvents.Contains(name.FullName) == isSelected)
        {
            Select([name.FullName], isSelected);
        }
    }

    private void Select(IEnumerable<string> fullNames, bool isSelected)
    {
        _settings.Update(settings => settings.Select(fullNames, isSelected));
    }

    private void Arrange()
    {
        Groups = _options.Where(option => option.Event.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            .GroupBy(option => option.Event.Sender)
            .Select(group => new EventOptionGroup(group.Key, group.OrderBy(option => option.Event.Name, StringComparer.Ordinal).ToArray()))
            .ToArray();
    }

    private void ShowSelection()
    {
        var excludedEvents = _settings.Current.ExcludedEvents.ToHashSet();
        foreach (var option in _options)
        {
            option.IsSelected = !excludedEvents.Contains(option.Event.FullName);
        }

        CountText = string.Create(CultureInfo.InvariantCulture, $"{_options.Count(option => option.IsSelected)} of {_options.Count} events");
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        ShowSelection();
        OnPropertyChanged(nameof(IsChanged));
        ResetCommand.NotifyCanExecuteChanged();
    }

    [LoggerMessage(LogLevel.Warning, "Revit returned no names of the events")]
    private static partial void LogLoadFailed(ILogger logger, Exception exception);
}
