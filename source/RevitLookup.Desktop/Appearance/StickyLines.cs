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

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Contains the attached properties with the settings of the sticky lines.
/// </summary>
/// <remarks>The trees and the lists inherit the values of their window.</remarks>
internal static partial class StickyLines
{
    /// <summary>
    ///     Gets a value indicating whether the parents and the groups of the first visible row remain at the top.
    /// </summary>
    /// <param name="control">The window, or a tree or a list in it.</param>
    /// <returns><see langword="true" /> if the lines remain at the top; otherwise, <see langword="false" />.</returns>
    [GeneratedAttachedProperty(DefaultValue = true, Inherits = true)]
    public static partial bool GetIsEnabled(Control control);

    /// <summary>
    ///     Gets the maximum number of parents at the top of a tree. 0 shows every parent.
    /// </summary>
    /// <param name="control">The window, or a tree in it.</param>
    /// <returns>The maximum number of parents.</returns>
    [GeneratedAttachedProperty(Inherits = true)]
    public static partial int GetMaxCount(Control control);
}
