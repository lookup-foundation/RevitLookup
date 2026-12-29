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

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents a row of the list.
/// </summary>
internal abstract partial class InspectorRow : ObservableObject
{
    /// <summary>
    ///     Gets the name in the first column.
    /// </summary>
    /// <value>An empty text while Revit hasn't returned the name.</value>
    public abstract string Name { get; }

    /// <summary>
    ///     Gets the noun that counts the rows of this kind in the header of a group.
    /// </summary>
    public virtual RowNoun Noun => RowNoun.Item;

    /// <summary>
    ///     Gets a value indicating whether the content of the row requires a request.
    /// </summary>
    public bool IsUnread { get; protected set; }

    /// <summary>
    ///     Gets the texts of the values that the row shows.
    /// </summary>
    protected virtual IEnumerable<string?> ValueTexts => [];

    /// <summary>
    ///     Gets the texts that the row doesn't show, for example an identifier or a number with all digits.
    /// </summary>
    protected virtual IEnumerable<string?> HiddenTexts => [];

    /// <summary>
    ///     Determines whether a search finds the row.
    /// </summary>
    /// <param name="searchText">The text of the search.</param>
    /// <returns><see langword="true" /> if the name or a visible value contains the text, or the text is a complete hidden text; otherwise, <see langword="false" />.</returns>
    /// <remarks>A person pastes an identifier as a whole. A part of a hidden text would find the row without a visible reason.</remarks>
    public virtual bool IsFound(string searchText)
    {
        return Contains(Name) || ValueTexts.Any(Contains) || HiddenTexts.Contains(searchText, StringComparer.OrdinalIgnoreCase);

        bool Contains(string? text)
        {
            return text?.Contains(searchText, StringComparison.CurrentCultureIgnoreCase) is true;
        }
    }
}
