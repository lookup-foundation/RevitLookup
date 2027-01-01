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

namespace RevitLookup.Desktop.Objects.Copying;

/// <summary>
///     Represents the formats in which a person can copy the selected rows.
/// </summary>
internal sealed record CopyFormats
{
    /// <summary>
    ///     Gets the formats of a list without a selected row.
    /// </summary>
    public static CopyFormats Empty { get; } = new() { Formats = [], RowCount = 0, ObjectCount = 0 };

    /// <summary>
    ///     Gets the formats that at least one row has.
    /// </summary>
    public required IReadOnlyList<CopyFormat> Formats { get; init; }

    /// <summary>
    ///     Gets the number of the rows.
    /// </summary>
    public required int RowCount { get; init; }

    /// <summary>
    ///     Gets the number of the objects whose IDs and names a person copies.
    /// </summary>
    public required int ObjectCount { get; init; }

    /// <summary>
    ///     Gets the format of the key Ctrl+C.
    /// </summary>
    public CopyFormat MainFormat { get; init; } = CopyFormat.ObjectName;
}
