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
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Geometry;

/// <summary>
///     Represents the shapes in the views of Revit that all windows show.
/// </summary>
/// <remarks>
///     <para>The add-in determines the list. A change of the settings changes the look of the visible shapes.</para>
///     <para>The user interface thread calls the methods and receives the events. Revit receives the requests one after another.</para>
/// </remarks>
internal sealed partial class DrawnShapes : ObservableObject, IDisposable
{
    private readonly IGeometry _geometry;
    private readonly ILogger<DrawnShapes> _logger;
    private readonly SemaphoreSlim _order = new(1);
    private readonly RevitRequests _requests;
    private readonly Dictionary<string, ShapeStyle> _sentStyles = [];
    private readonly RevitSession _session;
    private readonly CancellationTokenSource _stopping = new();
    private readonly CancellationToken _stoppingToken;
    private readonly GeometryStyles _styles;
    private readonly SynchronizationContext _synchronizationContext;
    private int _stateCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DrawnShapes" /> class.
    /// </summary>
    /// <param name="geometry">The contract that draws the shapes.</param>
    /// <param name="requests">The requests that wait for the end of a dialog or a command in Revit.</param>
    /// <param name="styles">The styles of the shapes.</param>
    /// <param name="session">The session with the background of the views.</param>
    /// <param name="synchronizationContext">The user interface thread, which receives the list from the thread of the connection.</param>
    /// <param name="logger">The logger of the failures.</param>
    public DrawnShapes(IGeometry geometry, RevitRequests requests, GeometryStyles styles, RevitSession session, SynchronizationContext synchronizationContext, ILogger<DrawnShapes> logger)
    {
        _geometry = geometry;
        _requests = requests;
        _styles = styles;
        _session = session;
        _synchronizationContext = synchronizationContext;
        _logger = logger;
        _stoppingToken = _stopping.Token;
        ColorSet = SelectColorSet(session.State);

        geometry.Changed += OnGeometryChanged;
        requests.IsWaitingChanged += OnRequestsIsWaitingChanged;
        styles.StylesChanged += OnStylesChanged;
        session.StateChanged += OnSessionStateChanged;
    }

    /// <summary>
    ///     Gets the shapes, including the ones that Revit failed to draw.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFailures), nameof(Summary))]
    public partial IReadOnlyList<DrawnShape> Shapes { get; private set; } = [];

    /// <summary>
    ///     Gets the colors of the shapes on the background of the views.
    /// </summary>
    [ObservableProperty]
    public partial ColorSet ColorSet { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether Revit failed to draw a shape.
    /// </summary>
    public bool HasFailures => Shapes.Any(static shape => shape.ErrorMessage is not null);

    /// <summary>
    ///     Gets the text with the number of the visible shapes.
    /// </summary>
    public string Summary => Shapes.Count(static shape => shape.ErrorMessage is null) is var count and not 1 ? string.Create(CultureInfo.InvariantCulture, $"{count:N0} shapes in Revit") : "1 shape in Revit";

    /// <summary>
    ///     Gets a value indicating whether a request waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => _requests.IsWaiting;

    /// <summary>
    ///     Finds the shape of a picture.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The shape, or <see langword="null" /> if Revit doesn't draw it.</returns>
    public DrawnShape? Find(ShapePicture picture)
    {
        return Shapes.FirstOrDefault(shape => shape.DocumentId == picture.DocumentId && shape.Path == picture.Path);
    }

    /// <summary>
    ///     Draws the geometry of a picture in the views of Revit.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task ShowAsync(ShapePicture picture)
    {
        if (_styles.Find(picture.Kind) is not { } kindStyle)
        {
            return;
        }

        await RunInOrderAsync(async () =>
        {
            var stateCount = _stateCount;
            var shapeId = await DrawAsync(picture.ObjectId, kindStyle);

            // The response can arrive before the event with the new state
            if (_stateCount == stateCount)
            {
                var shape = new DrawnShape { ShapeId = shapeId, ObjectId = picture.ObjectId, ShapeKind = picture.Kind, DocumentId = picture.DocumentId, Path = picture.Path, Name = picture.Name };
                Shapes = [..Shapes.Where(item => item.ShapeId != shapeId), shape];
            }
        });

        UpdateLooks();
    }

    /// <summary>
    ///     Hides a shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task HideAsync(DrawnShape shape)
    {
        return HideAsync([shape]);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _stopping.Cancel();
        _stopping.Dispose();
        _geometry.Changed -= OnGeometryChanged;
        _requests.IsWaitingChanged -= OnRequestsIsWaitingChanged;
        _styles.StylesChanged -= OnStylesChanged;
        _session.StateChanged -= OnSessionStateChanged;
    }

    [RelayCommand]
    private async Task HideAllAsync()
    {
        try
        {
            await HideAsync(Shapes);
        }
        catch (Exception exception) when (IsConnectionClosed(exception))
        {
            // The window closes together with the connection
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(_logger, exception);
        }
    }

    private Task HideAsync(IReadOnlyList<DrawnShape> shapes)
    {
        var shapeIds = shapes.Select(static shape => shape.ShapeId).ToArray();

        return RunInOrderAsync(async () =>
        {
            await _requests.SendAsync(token => _geometry.HideAsync(new HideShapesRequest { ShapeIds = shapeIds }, token), _stoppingToken);

            Shapes = Shapes.Where(shape => !shapeIds.Contains(shape.ShapeId)).ToArray();
        });
    }

    private void UpdateLooks()
    {
        if (!UpdateLooksCommand.IsRunning)
        {
            UpdateLooksCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task UpdateLooksAsync()
    {
        try
        {
            while (Shapes.Where(HasPreviousLook).Select(static shape => shape.ShapeId).ToArray() is { Length: > 0 } shapeIds)
            {
                foreach (var shapeId in shapeIds)
                {
                    await RunInOrderAsync(() => UpdateLookAsync(shapeId));
                }
            }
        }
        catch (Exception exception) when (IsConnectionClosed(exception))
        {
        }
    }

    private async Task UpdateLookAsync(string shapeId)
    {
        if (Shapes.FirstOrDefault(drawnShape => drawnShape.ShapeId == shapeId) is not { } shape || !HasPreviousLook(shape) || _styles.Find(shape.ShapeKind) is not { } kindStyle)
        {
            return;
        }

        try
        {
            await DrawAsync(shape.ObjectId, kindStyle);
        }
        catch (RemoteRpcException exception)
        {
            _sentStyles[shapeId] = GetStyle(kindStyle);
            LogRequestFailed(_logger, exception);
        }
    }

    private static bool IsConnectionClosed(Exception exception)
    {
        return exception is ConnectionLostException or ObjectDisposedException or OperationCanceledException;
    }

    private bool HasPreviousLook(DrawnShape shape)
    {
        return shape.ErrorMessage is null && _styles.Find(shape.ShapeKind) is { } kindStyle && _sentStyles.GetValueOrDefault(shape.ShapeId) != GetStyle(kindStyle);
    }

    private async Task<string> DrawAsync(string objectId, ShapeKindStyle kindStyle)
    {
        var style = GetStyle(kindStyle);
        var result = await _requests.SendAsync(token =>
        {
            style = GetStyle(kindStyle);

            return _geometry.DrawAsync(new DrawShapeRequest { ObjectId = objectId, Style = style }, token);
        }, _stoppingToken);

        _sentStyles[result.ShapeId] = style;

        return result.ShapeId;
    }

    private ShapeStyle GetStyle(ShapeKindStyle kindStyle)
    {
        return kindStyle.GetColors(ColorSet).Style;
    }

    private static ColorSet SelectColorSet(SessionState state)
    {
        return Color.TryParse(state.BackgroundColor, out var background) ? ColorSet.Select(background) : ColorSet.Light;
    }

    private async Task RunInOrderAsync(Func<Task> run)
    {
        await _order.WaitAsync(_stoppingToken);

        try
        {
            await run();
        }
        finally
        {
            _order.Release();
        }
    }

    private void OnGeometryChanged(object? sender, GeometryState state)
    {
        _synchronizationContext.Post(_ =>
        {
            _stateCount++;
            Shapes = state.Shapes;
        }, null);
    }

    private void OnRequestsIsWaitingChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        ColorSet = SelectColorSet(_session.State);
    }

    private void OnStylesChanged(object? sender, EventArgs eventArgs)
    {
        UpdateLooks();
    }

    partial void OnColorSetChanged(ColorSet value)
    {
        UpdateLooks();
    }

    [LoggerMessage(LogLevel.Warning, "Revit rejected a change of the shapes in its views")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}
