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

using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the data of the <see cref="ObjectNavigator.SectionFound" /> event: the objects of a command or of a path with the section that shows them.
/// </summary>
/// <param name="section">The section whose tree contains the objects.</param>
internal sealed class SectionFoundEventArgs(Section section) : EventArgs
{
    /// <summary>
    ///     Gets the section whose tree contains the objects.
    /// </summary>
    public Section Section { get; } = section;

    /// <summary>
    ///     Gets or initializes the identifiers of the objects that a command of Revit requested.
    /// </summary>
    public IReadOnlyList<string> ObjectIds { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the path that a person entered, or <see langword="null" /> for the objects of a command.
    /// </summary>
    public ResolvedPath? Path { get; init; }
}
