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

using Avalonia.Data.Converters;
using LookupFoundation.UI.Avalonia.Icons;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Contains the converters from the rows of a collection to their icons.
/// </summary>
internal static class ItemIcons
{
    /// <summary>
    ///     Gets the converter from <see cref="ItemRow.Kind" /> to the icon of the row.
    /// </summary>
    public static IValueConverter ItemSymbol { get; } = new FuncValueConverter<ItemKind, Symbol>(static kind => FindIcon(kind).Symbol);

    /// <summary>
    ///     Gets the converter from <see cref="ItemRow.Kind" /> to the name of the icon.
    /// </summary>
    public static IValueConverter ItemName { get; } = new FuncValueConverter<ItemKind, string>(static kind => FindIcon(kind).Name);

    private static (Symbol Symbol, string Name) FindIcon(ItemKind kind)
    {
        return kind is ItemKind.Variant ? (Symbol.BranchFork, "Variant") : (Symbol.TextBulletListLtr, "Item");
    }
}
