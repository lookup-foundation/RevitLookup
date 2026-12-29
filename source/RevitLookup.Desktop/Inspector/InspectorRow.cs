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
}
