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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ShapeView" /> and of <see cref="ShapeOptionsView" />.
/// </summary>
/// <param name="desktop">The services of the window with the geometry of a wall.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}" /> of the shape.</param>
internal sealed partial class ShapePageViewModel(EmulatedDesktop desktop, ILogger<ShapeViewModel> logger) : ObservableObject, IDisposable
{
    /// <summary>
    ///     The width where the height of the picture limits the size of each shape.
    /// </summary>
    public const double MaximumWidth = 216;

    private const string FacePath = "GetSideFaces()[0]";

    private static readonly Dictionary<ShapeKind, string> Paths = new()
    {
        [ShapeKind.Solid] = "Geometry[0].GetEnumerator()[0]",
        [ShapeKind.Face] = FacePath,
        [ShapeKind.Mesh] = $"{FacePath}.Triangulate()",
        [ShapeKind.Curve] = "Location.Curve",
        [ShapeKind.CurveLoop] = $"{FacePath}.GetEdgesAsCurveLoops()[0]",
        [ShapeKind.BoundingBox] = "BoundingBox[0]",
        [ShapeKind.Point] = "Location.Curve.GetEndPoint()[1]"
    };

    /// <summary>
    ///     Gets the kinds of the shapes.
    /// </summary>
    public static IReadOnlyList<ShapeKind> Kinds { get; } = [.. Paths.Keys];

    /// <summary>
    ///     Gets or sets the kind of the shape.
    /// </summary>
    [ObservableProperty]
    public partial ShapeKind Kind { get; set; } = Kinds[0];

    /// <summary>
    ///     Gets the shape, or <see langword="null" /> until Revit returns it.
    /// </summary>
    [ObservableProperty]
    public partial ShapeViewModel? Shape { get; private set; }

    /// <summary>
    ///     Gets or sets the width of the picture.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = MaximumWidth;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rejects each drawing.
    /// </summary>
    public bool HasDrawingError
    {
        get => desktop.Addin.Revit.ShouldFailDrawing;
        set => SetProperty(desktop.Addin.Revit.ShouldFailDrawing, value, desktop.Addin.Revit, static (revit, hasError) => revit.ShouldFailDrawing = hasError);
    }

    /// <summary>
    ///     Gets the XAML of the shape with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("geometry:ShapeView", [("Width", $"{Width}"), ("DataContext", "{Binding Shape}")]);

    /// <inheritdoc />
    public void Dispose()
    {
        Shape?.Dispose();
    }

    partial void OnKindChanged(ShapeKind value)
    {
        LoadCommand.Execute(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await desktop.ConnectAsync();

        var wall = desktop.Addin.Revit.Session.Document!.Walls[0];
        var reader = desktop.Services.GetRequiredService<ObjectReader>();
        var item = await reader.OpenAsync($"{wall.Key}.{Paths[Kind]}", documentId: null, CancellationToken.None);
        var preview = await reader.GetPreviewAsync(item.ObjectId, maxImageSize: default, CancellationToken.None);

        if (cancellationToken.IsCancellationRequested || ShapePicture.Create((ShapePreview)preview, item) is not { } picture)
        {
            return;
        }

        var previousShape = Shape;
        Shape = new ShapeViewModel(picture, desktop.Services.GetRequiredService<GeometryOptions>().Find(picture.Kind)!, desktop.Services.GetRequiredService<DrawnShapes>(), logger);
        previousShape?.Dispose();
    }
}
