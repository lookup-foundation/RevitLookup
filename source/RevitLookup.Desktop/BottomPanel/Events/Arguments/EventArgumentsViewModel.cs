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
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using StreamJsonRpc;

namespace RevitLookup.Desktop.BottomPanel.Events.Arguments;

/// <summary>
///     Represents the arguments of the selected event.
/// </summary>
/// <remarks>The arguments of the previous event are visible until Revit returns the ones of the next event, but at most during <see cref="InspectorViewModel.ReplacementDelay" />.</remarks>
internal sealed partial class EventArgumentsViewModel : ObservableObject, IDisposable
{
    private readonly EventArgumentsReader _argumentsReader;
    private readonly ILogger<EventArgumentsViewModel> _logger;
    private readonly SettingsFile<GeneralSettings> _settings;
    private readonly UpdateThrottle _updates;
    private int? _decimalDigitCount;
    private IReadOnlyList<InspectedMember>? _items;
    private string? _itemsFailure;
    private CancellationTokenSource? _loading;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventArgumentsViewModel" /> class.
    /// </summary>
    /// <param name="argumentsReader">The requests to Revit.</param>
    /// <param name="settings">The settings with the number of digits.</param>
    /// <param name="timeProvider">The clock of the delays.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EventArgumentsViewModel(EventArgumentsReader argumentsReader, SettingsFile<GeneralSettings> settings, TimeProvider timeProvider, ILogger<EventArgumentsViewModel> logger)
    {
        _argumentsReader = argumentsReader;
        _settings = settings;
        _logger = logger;
        _updates = new UpdateThrottle(timeProvider, ShowContent);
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
    public partial EventRow? Row { get; set; }

    /// <summary>
    ///     Gets the visible arguments, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial EventContent? Content { get; private set; }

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

        if (newValue is null)
        {
            CancelLoading();
            _updates.Stop();
            ShowContent();
        }
        else
        {
            _updates.Start();
            Load();
        }
    }

    private void Load()
    {
        CancelLoading();

        if (Row!.Members.Any(member => member.State is MemberState.Pending))
        {
            return;
        }

        var paths = Row.Members.SelectMany(EventMember.GetItemPaths).ToArray();
        if (paths.Length == 0)
        {
            ShowItems([]);
        }
        else
        {
            _ = LoadItemsAsync(Row, paths);
        }
    }

    private async Task LoadItemsAsync(EventRow row, IReadOnlyList<string> paths)
    {
        using var loading = new CancellationTokenSource();
        _loading = loading;

        try
        {
            var items = await _argumentsReader.ReadAsync(row.Event.ObjectId, paths, loading.Token);
            if (loading.IsCancellationRequested)
            {
                _argumentsReader.Release(items);

                return;
            }

            ShowItems(items);
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is RemoteRpcException or IOException or ObjectDisposedException)
        {
            LogItemsFailed(_logger, exception);

            if (!loading.IsCancellationRequested)
            {
                _itemsFailure = EventArgumentsReader.GetFailureReason(exception);
                ShowItems([]);
            }
        }
        finally
        {
            if (_loading == loading)
            {
                _loading = null;
            }
        }
    }

    private void CancelLoading()
    {
        _loading?.Cancel();
        _loading = null;

        if (_items is not null && !ReferenceEquals(_items, Content?.Items))
        {
            _argumentsReader.Release(_items);
        }

        _items = null;
        _itemsFailure = null;
    }

    private void ShowItems(IReadOnlyList<InspectedMember> items)
    {
        _items = items;
        _updates.Report(isComplete: true);
    }

    private void ShowContent()
    {
        var previousItems = Content?.Items;
        Content = Row is { } row ? new EventContent(row, _items, CreateMembers(row, _items)) { ItemsFailure = _itemsFailure } : null;

        if (previousItems is not null && !ReferenceEquals(previousItems, _items))
        {
            _argumentsReader.Release(previousItems);
        }
    }

    private IReadOnlyList<EventMember> CreateMembers(EventRow row, IReadOnlyList<InspectedMember>? items)
    {
        var members = new List<EventMember>();
        var position = 0;

        foreach (var member in row.Members)
        {
            var itemCount = EventMember.GetItemPaths(member).Count;
            members.Add(new EventMember(member, items?.Skip(position).Take(itemCount).ToArray(), _decimalDigitCount, Open));
            position += itemCount;
        }

        return members;
    }

    private void Open(InspectorTarget target)
    {
        Opened?.Invoke(this, [Content!.Row.Target, target]);
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        if (_settings.Current.DecimalDigitCount != _decimalDigitCount)
        {
            _decimalDigitCount = _settings.Current.DecimalDigitCount;
            Content = Content is { } content ? content with { Members = CreateMembers(content.Row, content.Items) } : null;
        }
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(EventRow.Members))
        {
            Load();
        }
    }

    [LoggerMessage(LogLevel.Warning, "Revit returned no items of the arguments")]
    private static partial void LogItemsFailed(ILogger logger, Exception exception);
}
