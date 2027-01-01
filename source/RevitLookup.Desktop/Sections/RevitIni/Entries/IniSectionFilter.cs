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

namespace RevitLookup.Desktop.Sections.RevitIni.Entries;

/// <summary>
///     Represents a choice of the filter by the section of the file.
/// </summary>
/// <param name="name">The text of the choice.</param>
/// <param name="section">The name of the section, or <see langword="null" /> for all of them.</param>
internal sealed partial class IniSectionFilter(string name, string? section) : ObservableObject
{
    /// <summary>
    ///     Gets the text of the choice.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     Gets the name of the section, or <see langword="null" /> for all of them.
    /// </summary>
    public string? Section { get; } = section;

    /// <summary>
    ///     Gets or sets the number of the entries.
    /// </summary>
    [ObservableProperty]
    public partial int Count { get; set; }
}
