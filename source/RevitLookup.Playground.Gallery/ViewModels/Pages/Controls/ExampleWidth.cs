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

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Contains the widths that limit the sliders of several pages.
/// </summary>
internal static class ExampleWidth
{
    /// <summary>
    ///     The width of the content in the narrowest details: an island of 170 without its margins.
    /// </summary>
    public const double NarrowestDetails = 152;

    /// <summary>
    ///     The width of the content in the details of a window with the default size.
    /// </summary>
    public const double DefaultDetails = 294;

    /// <summary>
    ///     The place for an example in the gallery window with its initial size, between two scroll bars of 12 pixels.
    /// </summary>
    public const double Available = 576;
}
