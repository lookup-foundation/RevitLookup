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
using StreamJsonRpc;

namespace RevitLookup.Desktop.Events;

/// <summary>
///     Represents the arguments of the selected event.
/// </summary>
/// <param name="argumentsReader">The requests to Revit.</param>
/// <param name="logger">The logger of the failures.</param>
internal sealed partial class EventArgumentsViewModel(EventArgumentsReader argumentsReader, ILogger<EventArgumentsViewModel> logger) : ObservableObject, IDisposable
{
    private IReadOnlyList<InspectedMember> _items = [];
    private CancellationTokenSource? _loading;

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
        argumentsReader.Release(_items);
        _items = [];
        Members = Row is { } row ? row.Members.Select(member => new EventMember(member, Open)).ToArray() : [];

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
            var items = await argumentsReader.ReadAsync(row.Event.ObjectId, members.SelectMany(member => member.ItemPaths).ToArray(), loading.Token);
            if (loading.IsCancellationRequested)
            {
                argumentsReader.Release(items);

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
            LogItemsFailed(logger, exception);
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
