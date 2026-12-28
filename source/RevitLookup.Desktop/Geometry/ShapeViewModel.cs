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
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Errors;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Geometry;

/// <summary>
///     Represents the picture of a geometry with the command that draws it in the views of Revit.
/// </summary>
internal sealed partial class ShapeViewModel : ObservableObject, IDisposable
{
    private readonly ILogger _logger;
    private readonly DrawnShapes _shapes;
    private string? _requestFailure;
    private bool? _requestedState;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ShapeViewModel" /> class.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <param name="options">The look of the kind.</param>
    /// <param name="shapes">The shapes in the views of Revit.</param>
    /// <param name="logger">The logger of the failures.</param>
    public ShapeViewModel(ShapePicture picture, ShapeOptions options, DrawnShapes shapes, ILogger logger)
    {
        _shapes = shapes;
        _logger = logger;
        Picture = picture;
        Options = options;

        shapes.PropertyChanged += OnShapesPropertyChanged;
    }

    /// <summary>
    ///     Gets the picture.
    /// </summary>
    public ShapePicture Picture { get; }

    /// <summary>
    ///     Gets the look of the kind.
    /// </summary>
    public ShapeOptions Options { get; }

    /// <summary>
    ///     Gets or sets a value indicating whether the views of Revit contain the geometry.
    /// </summary>
    /// <remarks>Before the response of Revit, the property returns the choice of the person.</remarks>
    public bool IsShown
    {
        get => _requestedState ?? _shapes.Find(Picture) is { ErrorMessage: null };
        set
        {
            _requestedState = value;
            _requestFailure = null;

            if (!ApplyCommand.IsRunning)
            {
                ApplyCommand.Execute(null);
            }

            OnPropertyChanged(string.Empty);
        }
    }

    /// <summary>
    ///     Gets the reason why the views of Revit don't contain the geometry, or <see langword="null" />.
    /// </summary>
    public string? ErrorMessage => _requestFailure ?? (_requestedState is null ? _shapes.Find(Picture)?.ErrorMessage : null);

    /// <summary>
    ///     Gets a value indicating whether a change of the shapes waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => _shapes.IsWaiting;

    /// <inheritdoc />
    public void Dispose()
    {
        _shapes.PropertyChanged -= OnShapesPropertyChanged;
    }

    // The choice can change during a request, and the last one counts
    [RelayCommand]
    private async Task ApplyAsync()
    {
        while (_requestedState is { } isShown)
        {
            try
            {
                await ApplyAsync(isShown);
            }
            catch (Exception exception) when (exception is ConnectionLostException or ObjectDisposedException or OperationCanceledException)
            {
                // The window closes together with the connection
            }
            catch (RemoteRpcException exception)
            {
                LogRequestFailed(_logger, exception);
                _requestFailure = exception.DeserializedErrorData is NotFoundError ? "Open a view of the document and try again." : exception.UserMessage;
            }

            if (_requestedState == isShown)
            {
                _requestedState = null;
            }
        }

        OnPropertyChanged(string.Empty);
    }

    private async Task ApplyAsync(bool isShown)
    {
        if (isShown)
        {
            await _shapes.ShowAsync(Picture);
        }
        else if (_shapes.Find(Picture) is { } shape)
        {
            await _shapes.HideAsync(shape);
        }
    }

    private void OnShapesPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        OnPropertyChanged(string.Empty);
    }

    [LoggerMessage(LogLevel.Warning, "Revit rejected a request to draw or to hide a geometry")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}
