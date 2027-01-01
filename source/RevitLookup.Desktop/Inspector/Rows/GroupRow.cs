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

using System.Globalization;
using CommunityToolkit.Mvvm.Input;

namespace RevitLookup.Desktop.Inspector.Rows;

/// <summary>
///     Represents the header of a group of rows.
/// </summary>
/// <param name="name">The name of the group.</param>
/// <param name="count">The number of the rows in the group.</param>
/// <param name="countFormat">The format of the number of the rows.</param>
/// <param name="isExpanded">A value indicating whether the rows of the group are visible.</param>
/// <param name="toggle">The action that shows or hides the rows of the group.</param>
internal sealed partial class GroupRow(string name, int count, RowCountFormat countFormat, bool isExpanded, Action<GroupRow> toggle) : InspectorRow
{
    /// <inheritdoc />
    public override string Name { get; } = name;

    /// <summary>
    ///     Gets the number of the rows in the group.
    /// </summary>
    public int Count { get; } = count;

    /// <summary>
    ///     Gets the number with the kind of the rows, for example <c>23 members</c>.
    /// </summary>
    /// <value>Only the number if the name of the group is the noun of the rows, for example <c>Items</c>.</value>
    public string CountText { get; } = name.EndsWith(countFormat.Plural, StringComparison.OrdinalIgnoreCase) ? count.ToString("N0", CultureInfo.InvariantCulture) : countFormat.Format(count);

    /// <summary>
    ///     Gets a value indicating whether the rows of the group are visible.
    /// </summary>
    public bool IsExpanded { get; } = isExpanded;

    /// <summary>
    ///     Determines whether another header looks the same.
    /// </summary>
    /// <param name="other">The other header.</param>
    /// <returns><see langword="true" /> if the headers look the same; otherwise, <see langword="false" />.</returns>
    public bool IsSame(GroupRow other)
    {
        return Name == other.Name && CountText == other.CountText && IsExpanded == other.IsExpanded;
    }

    /// <inheritdoc />
    /// <remarks>The method shows or hides the rows of the group.</remarks>
    public override bool TryOpen(bool isNewWindow)
    {
        if (isNewWindow)
        {
            return false;
        }

        Toggle();

        return true;
    }

    [RelayCommand]
    private void Toggle()
    {
        toggle(this);
    }
}
