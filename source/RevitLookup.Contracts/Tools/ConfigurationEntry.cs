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
///     Represents an entry of <c>Revit.ini</c>.
/// </summary>
public sealed record ConfigurationEntry
{
    /// <summary>
    ///     Gets or initializes the name of the section.
    /// </summary>
    public required string Section { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the entry.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the value of the entry.
    /// </summary>
    public required string Value { get; init; }

    /// <summary>
    ///     Gets or initializes the value in a new installation of Revit, or <see langword="null" /> if a new installation has no such entry.
    /// </summary>
    public string? DefaultValue { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit reads the entry.
    /// </summary>
    /// <remarks>A semicolon precedes a disabled entry in the file.</remarks>
    public required bool IsEnabled { get; init; }
}
