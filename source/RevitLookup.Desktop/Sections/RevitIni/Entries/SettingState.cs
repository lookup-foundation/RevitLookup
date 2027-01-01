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

using RevitLookup.Desktop.Sections.RevitIni.Format;

namespace RevitLookup.Desktop.Sections.RevitIni.Entries;

/// <summary>
///     Represents an entry of <c>Revit.ini</c> together with its default value and its change in this session.
/// </summary>
/// <param name="Key">The section and the name.</param>
/// <param name="Value">The value of the entry. An entry that is missing from the file has the default value.</param>
internal sealed record SettingState(EntryKey Key, string Value)
{
    /// <summary>
    ///     Gets or initializes the value in a new installation, or <see langword="null" /> if it is unknown.
    /// </summary>
    public string? DefaultValue { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether Revit reads the entry from the file.
    /// </summary>
    public bool IsEnabled { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the file contains the entry.
    /// </summary>
    public bool IsInFile { get; init; }

    /// <summary>
    ///     Gets or initializes the change of the entry in this session, or <see langword="null" /> if the entry is the same.
    /// </summary>
    public SettingNote? Note { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit uses another value than a new installation.
    /// </summary>
    /// <remarks>An enabled entry with an unknown default value counts as another value.</remarks>
    public bool IsModified => IsEnabled && Value != DefaultValue;

    /// <summary>
    ///     Gets a value indicating whether the entry can revert to its default value.
    /// </summary>
    public bool CanRevertToDefault => IsModified && DefaultValue is not null;
}
