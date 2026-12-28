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

using Autodesk.Windows;

namespace RevitLookup.Inspection.EntryPoints;

/// <summary>
///     Provides the parts of the ribbon of Revit.
/// </summary>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal static class RibbonContent
{
    /// <summary>
    ///     Gets the tabs of the ribbon.
    /// </summary>
    public static IReadOnlyList<RibbonTab> Tabs => [..ComponentManager.Ribbon.Tabs];

    /// <summary>
    ///     Returns the children of a part of the ribbon.
    /// </summary>
    /// <param name="value">The type <see cref="ComponentManager" />, a tab, or a panel.</param>
    /// <returns>The children, or <see langword="null" /> if the object is another one.</returns>
    public static object? FindChildren(object value)
    {
        return value switch
        {
            Type type when type == typeof(ComponentManager) => Tabs,
            RibbonTab tab => tab.Panels,
            RibbonPanel panel => GetButtons(panel),
            _ => null
        };
    }

    /// <summary>
    ///     Returns the buttons and the other controls of a panel.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The controls without the separators. A column of small buttons is replaced with its buttons.</returns>
    public static IReadOnlyList<RibbonItem> GetButtons(RibbonPanel panel)
    {
        return panel.Source is { } source ? [..GetButtons(source.Items)] : [];
    }

    private static IEnumerable<RibbonItem> GetButtons(IEnumerable<RibbonItem> items)
    {
        return items.SelectMany(static item => item switch
        {
            RibbonRowPanel row => GetButtons(row.Items),
            RibbonSeparator or RibbonRowBreak or RibbonPanelBreak => [],
            _ => [item]
        });
    }
}
