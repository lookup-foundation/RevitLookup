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

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Specifies the part of the window that receives the keys.
/// </summary>
internal enum SectionPart
{
    /// <summary>
    ///     The content in the middle, and each place outside the other parts.
    /// </summary>
    Content,

    /// <summary>
    ///     The left pane of the section with its tools and its search.
    /// </summary>
    LeftPane,

    /// <summary>
    ///     The panel at the bottom of the window.
    /// </summary>
    BottomPanel
}
