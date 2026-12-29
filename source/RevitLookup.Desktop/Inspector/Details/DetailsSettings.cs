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

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the choice of a person for the pane at the right of the members.
/// </summary>
internal sealed record DetailsSettings
{
    /// <summary>
    ///     Gets a value indicating whether the pane is visible in a window that is wide enough for it.
    /// </summary>
    /// <value>Defaults to <see langword="true" />.</value>
    public bool IsVisible { get; init; } = true;

    /// <summary>
    ///     Gets a value indicating whether the pane is visible next to a table or charts.
    /// </summary>
    public bool IsVisibleForWideContent { get; init; }
}
