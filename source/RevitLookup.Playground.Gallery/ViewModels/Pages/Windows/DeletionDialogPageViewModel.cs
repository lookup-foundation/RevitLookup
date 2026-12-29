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
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Deletion;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Windows;

/// <summary>
///     Represents the options of <see cref="DeletionDialog" />.
/// </summary>
internal sealed partial class DeletionDialogPageViewModel : ObservableObject
{
    private readonly EmulatedDesktop _desktop;
    private readonly DeletionDialog _dialog;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DeletionDialogPageViewModel" /> class.
    /// </summary>
    /// <param name="desktop">The emulated Revit with the elements.</param>
    /// <param name="dialogService">The dialogs of the gallery.</param>
    public DeletionDialogPageViewModel(EmulatedDesktop desktop, IContentDialogService dialogService)
    {
        _desktop = desktop;
        _dialog = new DeletionDialog(dialogService);

        var document = desktop.Addin.Revit.Session.Document!;
        Elements = [document.GetElements("Walls")[0], document.GetElements("Views").Concat(document.GetElements("Schedules")).MaxBy(static view => view.Title.Length)!];
        Element = Elements[0];
    }

    /// <summary>
    ///     Gets an element that the dialog names by its class and ID, and the view with the longest name.
    /// </summary>
    public IReadOnlyList<SampleElement> Elements { get; }

    /// <summary>
    ///     Gets or sets the element that the dialog names.
    /// </summary>
    [ObservableProperty]
    public partial SampleElement Element { get; set; }

    /// <summary>
    ///     Gets or sets the number of the elements.
    /// </summary>
    [ObservableProperty]
    public partial int ElementCount { get; set; } = 1;

    /// <summary>
    ///     Gets a value indicating whether a person confirmed the deletion in the last dialog.
    /// </summary>
    [ObservableProperty]
    public partial bool IsConfirmed { get; private set; }

    [RelayCommand]
    private async Task ShowAsync()
    {
        await _desktop.ConnectAsync();

        var element = await _desktop.Services.GetRequiredService<ObjectReader>().OpenAsync(Element.Key!, documentId: null, CancellationToken.None);
        IsConfirmed = await _dialog.ConfirmAsync([.. Enumerable.Repeat(element, ElementCount)]);
    }
}
