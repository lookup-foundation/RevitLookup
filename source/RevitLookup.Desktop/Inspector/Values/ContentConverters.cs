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
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Contains the converters from the content of the rows to the values that the window shows.
/// </summary>
/// <remarks>A binding converts the content when its row becomes visible.</remarks>
internal static class ContentConverters
{
    /// <summary>
    ///     Gets the converter from the content of a member to its value or to the field that changes it.
    /// </summary>
    public static IValueConverter Member { get; } = new FuncValueConverter<MemberContent, object?>(content => content is null ? null : content.Editor ?? (object)ValueFormatter.Format(content));

    /// <summary>
    ///     Gets the converter from the content of an item to its description.
    /// </summary>
    public static IValueConverter Item { get; } = new FuncValueConverter<ItemContent, string?>(content => content is { IsDeleted: true } ? "Deleted" : content?.Description);

    /// <summary>
    ///     Gets the converter from the name of a member to the width of the bar that shows the place of its value.
    /// </summary>
    /// <remarks>The widths differ, because the values have different lengths.</remarks>
    public static IValueConverter PendingWidth { get; } = new FuncValueConverter<string, double>(name => GetPendingWidth(name?.Length ?? 0));

    /// <summary>
    ///     Gets the converter from the index of a row without a name to the width of its bars.
    /// </summary>
    public static IValueConverter PendingRowWidth { get; } = new FuncValueConverter<int, double>(GetPendingWidth);

    private static double GetPendingWidth(int number)
    {
        return 48 + number * 37 % 112;
    }
}
