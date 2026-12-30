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

using Avalonia;
using Avalonia.Controls;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the header of a tab: a picture, the name and the state of the subject, and the purpose of the tab.
/// </summary>
/// <remarks>The content of the control is an action at the right edge. The classes <c>inactive</c>, <c>success</c>, and <c>caution</c> show an icon before the state.</remarks>
internal sealed partial class PageHeader : ContentControl
{
    /// <summary>
    ///     Gets or sets the picture.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Picture { get; set; }

    /// <summary>
    ///     Gets or sets the name of the subject.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    /// <summary>
    ///     Gets or sets the state of the subject.
    /// </summary>
    /// <value>One short line, or <see langword="null" /> if the subject has no state.</value>
    [GeneratedStyledProperty]
    public partial string? State { get; set; }

    /// <summary>
    ///     Gets or sets the purpose of the tab.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Description { get; set; }
}
