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
using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.Deletion;

/// <summary>
///     Asks a person in a dialog over the content of the window.
/// </summary>
/// <param name="dialogService">The service that shows the dialog.</param>
internal sealed class DeletionDialog(IContentDialogService dialogService) : IDeletionDialog
{
    /// <inheritdoc />
    /// <remarks>After the decision, the keyboard acts on the same rows as before the question.</remarks>
    public async Task<bool> ConfirmAsync(IReadOnlyList<InspectedObject> elements)
    {
        var focusedElement = TopLevel.GetTopLevel(dialogService.GetHost())?.FocusManager.GetFocusedElement();
        var result = await dialogService.ShowAsync(new ContentDialog
        {
            Title = elements is [var element] ? $"Delete {InspectorTarget.GetName(element)}?" : string.Create(CultureInfo.InvariantCulture, $"Delete {elements.Count:N0} elements?"),
            Content = $"Revit also deletes the elements that depend on {(elements.Count == 1 ? "it" : "them")}. You can undo the change in Revit.",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close
        });

        focusedElement?.Focus();

        return result is ContentDialogResult.Primary;
    }
}
