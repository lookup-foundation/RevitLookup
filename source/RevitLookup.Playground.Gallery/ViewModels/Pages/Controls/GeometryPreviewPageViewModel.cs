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
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Geometry.Styles.Definitions;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="GeometryPreview" /> and of <see cref="ShapeKindStyleView" />.
/// </summary>
/// <param name="desktop">The services of the window with the objects that Revit draws.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}" /> of the shape.</param>
internal sealed partial class GeometryPreviewPageViewModel(PageDesktop desktop, ILogger<GeometryPreviewViewModel> logger) : ObservableObject, IDisposable
{
    /// <summary>
    ///     The largest width of the picture.
    /// </summary>
    /// <remarks>The narrowest window has space for a picture with this width.</remarks>
    public const double MaximumWidth = 440;

    private const string SolidPath = "Geometry[0][0]";
    private const string FacePath = $"{SolidPath}.Faces[0]";

    private static readonly Dictionary<ShapeKind, string> Paths = new()
    {
        [ShapeKind.Solid] = SolidPath,
        [ShapeKind.Face] = FacePath,
        [ShapeKind.Mesh] = $"{FacePath}.Triangulate()",
        [ShapeKind.Curve] = "Location.Curve",
        [ShapeKind.CurveLoop] = $"{FacePath}.GetEdgesAsCurveLoops()[0]",
        [ShapeKind.BoundingBox] = "BoundingBox[0]",
        [ShapeKind.Point] = "Location.Curve.Origin"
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
    public partial GeometryPreviewViewModel? Shape { get; private set; }

    /// <summary>
    ///     Gets or sets the width of the picture.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = MaximumWidth;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rejects each drawing.
    /// </summary>
    public bool ShouldFailDrawing
    {
        get => desktop.Addin.Revit.Settings.ShouldFailDrawing;
        set => SetProperty(desktop.Addin.Revit.Settings.ShouldFailDrawing, value, desktop.Addin.Revit, static (revit, shouldFail) => revit.Settings = revit.Settings with { ShouldFailDrawing = shouldFail });
    }

    /// <summary>
    ///     Gets the XAML of the shape with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("geometry:GeometryPreview", [("Width", $"{Width}"), ("DataContext", "{Binding Shape}")]);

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
        var wall = desktop.Addin.Revit.Session.ActiveDocument!.Walls[0];
        var item = await desktop.OpenAsync($"{wall.Id}.{Paths[Kind]}");
        var preview = (ShapePreview)await desktop.Reader.GetPreviewAsync(item.ObjectId, maxImageSize: default, CancellationToken.None);

        var sample = ShapeDefinition.All.Single(definition => definition.Kind == preview.ShapeKind).Sample with { DocumentId = preview.DocumentId, Path = preview.Path };

        if (cancellationToken.IsCancellationRequested || ShapePicture.Create(sample, item, NumberFormat.AllDigits) is not { } picture)
        {
            return;
        }

        var previousShape = Shape;
        Shape = new GeometryPreviewViewModel(picture, desktop.Services.GetRequiredService<GeometryStyles>().Find(picture.Kind)!, desktop.Services.GetRequiredService<DrawnShapes>(), logger);
        previousShape?.Dispose();
    }
}
