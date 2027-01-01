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

namespace RevitLookup.Desktop.Sections.RevitIni.Entries;

/// <summary>
///     Determines the entries that the table shows.
/// </summary>
internal enum ShownEntries
{
    /// <summary>
    ///     Shows the entries of the file and the entries that have only a default value.
    /// </summary>
    All,

    /// <summary>
    ///     Shows the entries that Revit reads from the file.
    /// </summary>
    Enabled,

    /// <summary>
    ///     Shows the enabled entries with another value than in a new installation.
    /// </summary>
    Modified
}
