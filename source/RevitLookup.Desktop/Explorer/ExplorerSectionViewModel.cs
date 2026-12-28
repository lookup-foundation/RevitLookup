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

using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents a section with a tree at the left.
/// </summary>
/// <param name="section">The section.</param>
/// <param name="explorer">The tree with its search.</param>
internal abstract class ExplorerSectionViewModel(Section section, ExplorerViewModel explorer) : SectionViewModel(section)
{
    /// <summary>
    ///     Gets the tree with its search.
    /// </summary>
    public ExplorerViewModel Explorer { get; } = explorer;

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        Explorer.CopyFrom(((ExplorerSectionViewModel)source).Explorer);
    }
}
