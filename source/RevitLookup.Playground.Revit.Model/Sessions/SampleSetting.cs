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

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents an entry of the settings of the emulated Revit.
/// </summary>
/// <param name="Section">The name of the section.</param>
/// <param name="Name">The name of the entry.</param>
internal sealed record SampleSetting(string Section, string Name)
{
    /// <summary>
    ///     Gets or initializes the value in the file of the user, or <see langword="null" /> if the file doesn't contain the entry.
    /// </summary>
    public string? Value { get; init; }

    /// <summary>
    ///     Gets or initializes the value of a new installation, or <see langword="null" /> if Revit creates the entry later.
    /// </summary>
    public string? DefaultValue { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether a semicolon disables the entry in the file of the user.
    /// </summary>
    public bool IsDisabled { get; init; }
}
