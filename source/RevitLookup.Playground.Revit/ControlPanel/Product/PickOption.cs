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

using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Playground.Revit.ControlPanel.Product;

/// <summary>
///     Represents a command on the ribbon that opens a picked object.
/// </summary>
/// <param name="Kind">The kind of the object.</param>
internal sealed record PickOption(PickKind Kind)
{
    /// <summary>
    ///     Gets or initializes the name of the object.
    /// </summary>
    public required string ObjectName { get; init; }

    /// <summary>
    ///     Gets the text of the button on the ribbon.
    /// </summary>
    public string Name => $"Pick {ObjectName}";

    /// <summary>
    ///     Gets or initializes the icon of the button on the ribbon.
    /// </summary>
    public required Symbol Icon { get; init; }

    /// <summary>
    ///     Gets or initializes the tooltip of the button on the ribbon.
    /// </summary>
    public required string Description { get; init; }
}
