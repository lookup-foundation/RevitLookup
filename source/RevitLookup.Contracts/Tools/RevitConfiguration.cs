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

namespace RevitLookup.Contracts.Tools;

/// <summary>
///     Represents the contents of <c>Revit.ini</c>.
/// </summary>
public sealed record RevitConfiguration
{
    /// <summary>
    ///     Gets or initializes the path of the file.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the entries in the order of the file.
    /// </summary>
    public required IReadOnlyList<ConfigurationEntry> Entries { get; init; }
}
