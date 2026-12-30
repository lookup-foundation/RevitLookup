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
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Revit.Model.Constructions;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="CompoundStructureView" />.
/// </summary>
/// <param name="desktop">The emulated Revit with the types of the walls and the floors.</param>
internal sealed partial class CompoundStructurePageViewModel(EmulatedDesktop desktop) : ObservableObject
{
    /// <summary>
    ///     The width where the longest name of a material fits.
    /// </summary>
    public const double MaximumWidth = 368;

    /// <summary>
    ///     Gets the names of the constructions from the one with the most layers to the ones with a single layer.
    /// </summary>
    public static IReadOnlyList<string> Constructions { get; } =
    [
        .. WallConstructions.All
            .Concat(FloorConstructions.All)
            .Where(static construction => construction.Layers.Count > 0)
            .OrderByDescending(static construction => construction.Layers.Count)
            .Select(static construction => construction.Name)
    ];

    /// <summary>
    ///     Gets or sets the name of the construction.
    /// </summary>
    [ObservableProperty]
    public partial string Construction { get; set; } = Constructions[0];

    /// <summary>
    ///     Gets or sets the width of the picture.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = ExampleWidth.DefaultDetails;

    /// <summary>
    ///     Gets the name of the last material that a person opened, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? OpenMaterial { get; private set; }

    /// <summary>
    ///     Gets the layers of the construction, or <see langword="null" /> until Revit returns them.
    /// </summary>
    [ObservableProperty]
    public partial LayersPicture? Picture { get; private set; }

    /// <summary>
    ///     Gets the XAML of the layers with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("pictures:CompoundStructureView", [("Width", $"{Width}"), ("DataContext", "{Binding Picture}"), ("MaterialCommand", "{Binding OpenCommand}")]);

    partial void OnConstructionChanged(string value)
    {
        LoadCommand.Execute(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var document = desktop.Addin.Revit.Session.Document!;
        var elementType = document.GetElementTypes("Walls").Concat(document.GetElementTypes("Floors")).First(elementType => elementType.Name == Construction);
        var item = await desktop.OpenAsync($"{elementType.Id}");
        var preview = await desktop.Reader.GetPreviewAsync(item.ObjectId, maxImageSize: default, CancellationToken.None);

        if (!cancellationToken.IsCancellationRequested)
        {
            Picture = LayersPicture.Create((CompoundStructurePreview)preview, decimalDigitCount: null);
        }
    }

    [RelayCommand]
    private void Open(LayerItem layer)
    {
        OpenMaterial = layer.Material;
    }
}
