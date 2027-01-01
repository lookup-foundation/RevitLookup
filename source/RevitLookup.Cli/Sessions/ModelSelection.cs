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

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Represents the Revit and the document of a command.
/// </summary>
internal sealed record ModelSelection
{
    /// <summary>
    ///     Gets or initializes the identifier of the process or the year of Revit, or <see langword="null" /> for the only open Revit.
    /// </summary>
    public required string? Session { get; init; }

    /// <summary>
    ///     Gets or initializes the title of the document, or <see langword="null" /> for the active document.
    /// </summary>
    public required string? Document { get; init; }
}
