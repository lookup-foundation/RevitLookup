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

using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Model;

/// <summary>
///     Represents the values that a command writes to the parameters of elements.
/// </summary>
internal sealed record ParameterAssignment
{
    /// <summary>
    ///     Gets or initializes the Revit and the document.
    /// </summary>
    public required ModelSelection Selection { get; init; }

    /// <summary>
    ///     Gets or initializes the identifiers of the elements.
    /// </summary>
    public required IReadOnlyList<string> ElementIds { get; init; }

    /// <summary>
    ///     Gets or initializes the names of the parameters and their values in the units of the project.
    /// </summary>
    public required IReadOnlyList<KeyValuePair<string, string>> Values { get; init; }
}
