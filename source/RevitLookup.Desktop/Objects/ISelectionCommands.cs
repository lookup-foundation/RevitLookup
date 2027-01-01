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

using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Objects.Copying;

namespace RevitLookup.Desktop.Objects;

/// <summary>
///     Defines the commands of a person on the objects in the selected rows.
/// </summary>
internal interface ISelectionCommands
{
    /// <summary>
    ///     Gets the command that runs a command of an object and opens the objects that it returned.
    /// </summary>
    IAsyncRelayCommand<TargetedAction> RunActionCommand { get; }

    /// <summary>
    ///     Gets the command that selects the objects in Revit.
    /// </summary>
    IAsyncRelayCommand SelectInRevitCommand { get; }

    /// <summary>
    ///     Gets the command that selects the objects and zooms the view of Revit to them.
    /// </summary>
    IAsyncRelayCommand ShowInRevitCommand { get; }

    /// <summary>
    ///     Gets the command that deletes the elements after a confirmation.
    /// </summary>
    IAsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    ///     Creates the text of the selected rows for the clipboard.
    /// </summary>
    /// <param name="format">The format, or <see langword="null" /> for the one of the key Ctrl+C.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the text, or <see langword="null" /> if no row has a text, a person canceled the operation, or a request failed.
    /// </returns>
    Task<string?> CreateCopyTextAsync(CopyFormat? format);
}
