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

using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Objects.Menus;

namespace RevitLookup.Desktop.Inspector.Comparison.Table.Columns;

/// <summary>
///     Creates the commands in the header of a column.
/// </summary>
internal static class ColumnMenu
{
    /// <summary>
    ///     Creates the groups of the commands.
    /// </summary>
    /// <param name="member">The member of the column.</param>
    /// <param name="comparisonState">The choices of a person for the columns.</param>
    /// <returns>The commands, which a line separates between the groups.</returns>
    public static IEnumerable<IReadOnlyList<Control>> CreateGroups(ComparedMemberRow member, ComparisonState comparisonState)
    {
        yield return [CommandMenu.CreateItem(member.PinCommandName, gesture: null, () => member.TogglePinCommand.Execute(null), member.IsPinned ? Symbol.PinOff : Symbol.Pin)];

        yield return
        [
            CommandMenu.CreateItem("Hide Column", gesture: null, () => comparisonState.SetColumnVisibility(member.Values.Key, isVisible: false)),
            ..comparisonState.Columns.HasHiddenColumns ? [CommandMenu.CreateItem("Show All Columns", gesture: null, comparisonState.ShowAllColumns)] : Array.Empty<Control>()
        ];
    }
}
