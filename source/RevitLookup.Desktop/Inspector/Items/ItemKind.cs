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

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Specifies what the first column of an object contains.
/// </summary>
internal enum ItemKind
{
    /// <summary>
    ///     The object of a set, whose name is in the first column.
    /// </summary>
    Object,

    /// <summary>
    ///     The item of a collection, whose number or key is in the first column.
    /// </summary>
    Item,

    /// <summary>
    ///     The value of a member for one of several arguments, whose name is in the first column.
    /// </summary>
    Variant
}
