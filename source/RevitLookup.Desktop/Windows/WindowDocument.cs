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
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Represents the document of a window.
/// </summary>
/// <param name="session">The session with the open documents.</param>
/// <remarks>All sections of the window share the instance.</remarks>
internal sealed partial class WindowDocument(RevitSession session) : ObservableObject
{
    /// <summary>
    ///     Gets or sets the identifier of the document, or <see langword="null" /> if the window has no document.
    /// </summary>
    [ObservableProperty]
    public partial string? Id { get; set; }

    /// <summary>
    ///     Gets the current name of the document, or <see langword="null" /> if the window has no document or if Revit doesn't list it among the open ones.
    /// </summary>
    public string? Name => session.State.Documents.FirstOrDefault(document => document.Id == Id)?.Name;
}
