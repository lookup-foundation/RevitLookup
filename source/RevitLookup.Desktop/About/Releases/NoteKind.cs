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

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Determines the look of a block in the notes of a release.
/// </summary>
internal enum NoteKind
{
    /// <summary>
    ///     Shows a paragraph.
    /// </summary>
    Text,

    /// <summary>
    ///     Shows a heading in bold with a distance to the previous block.
    /// </summary>
    Heading,

    /// <summary>
    ///     Shows a bullet before the text.
    /// </summary>
    Bullet
}
