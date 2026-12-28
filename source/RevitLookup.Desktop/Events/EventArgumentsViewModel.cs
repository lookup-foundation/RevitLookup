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
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Events;

/// <summary>
///     Represents the arguments of the selected event.
/// </summary>
internal sealed partial class EventArgumentsViewModel : ObservableObject, IDisposable
{
    private readonly EventArgumentsReader _argumentsReader;
    private readonly ILogger<EventArgumentsViewModel> _logger;
    private readonly SettingsFile<GeneralSettings> _settings;
    private int? _decimalDigitCount;
    private IReadOnlyList<InspectedMember> _items = [];
    private CancellationTokenSource? _loading;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventArgumentsViewModel" /> class.
    /// </summary>
    /// <param name="argumentsReader">The requests to Revit.</param>
    /// <param name="settings">The settings with the number of digits.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EventArgumentsViewModel(EventArgumentsReader argumentsReader, SettingsFile<GeneralSettings> settings, ILogger<EventArgumentsViewModel> logger)
    {
        _argumentsReader = argumentsReader;
        _settings = settings;
        _logger = logger;
        _decimalDigitCount = settings.Current.DecimalDigitCount;
        settings.Changed += OnSettingsChanged;
    }

    /// <summary>
    ///     An event that is raised when a person opens a value. The argument contains the path from the arguments to the value.
    /// </summary>
    public event EventHandler<IReadOnlyList<InspectorTarget>>? Opened;

    /// <summary>
    ///     Gets or sets the selected event, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial EventRow? Row { get; set; }

    /// <summary>
    ///     Gets the members of the arguments.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<EventMember> Members { get; private set; } = [];

    /// <summary>
    ///     Gets a value indicating whether the arguments don't describe the event.
    /// </summary>
    public bool IsEmpty => Row is { HasMembers: false };

    /// <inheritdoc />
    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        Row = null;
    }

    partial void OnRowChanged(EventRow? oldValue, EventRow? newValue)
    {
        oldValue?.PropertyChanged -= OnRowPropertyChanged;
        newValue?.PropertyChanged += OnRowPropertyChanged;

        ShowMembers();
    }

    private void ShowMembers()
    {
        _loading?.Cancel();
        _argumentsReader.Release(_items);
        _items = [];
        Members = Row is { } row ? row.Members.Select(member => new EventMember(member, _decimalDigitCount, Open)).ToArray() : [];

        if (Members.Any(member => member.ItemPaths.Count > 0))
        {
            _ = LoadItemsAsync(Row!, Members);
        }
    }

    private async Task LoadItemsAsync(EventRow row, IReadOnlyList<EventMember> members)
    {
        using var loading = new CancellationTokenSource();
        _loading = loading;

        try
        {
            var items = await _argumentsReader.ReadAsync(row.Event.ObjectId, members.SelectMany(member => member.ItemPaths).ToArray(), loading.Token);
            if (loading.IsCancellationRequested)
            {
                _argumentsReader.Release(items);

                return;
            }

            _items = items;
            foreach (var member in members)
            {
                member.ShowItems(items.Take(member.ItemPaths.Count));
                items = items.Skip(member.ItemPaths.Count).ToArray();
            }
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is RemoteRpcException or IOException or ObjectDisposedException)
        {
            LogItemsFailed(_logger, exception);
        }
        finally
        {
            if (_loading == loading)
            {
                _loading = null;
            }
        }
    }

    private void Open(InspectorTarget target)
    {
        Opened?.Invoke(this, [Row!.Target, target]);
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        if (_settings.Current.DecimalDigitCount != _decimalDigitCount)
        {
            _decimalDigitCount = _settings.Current.DecimalDigitCount;
            ShowMembers();
        }
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(EventRow.Members))
        {
            ShowMembers();
        }
    }

    [LoggerMessage(LogLevel.Warning, "Revit returned no items of the arguments")]
    private static partial void LogItemsFailed(ILogger logger, Exception exception);
}
