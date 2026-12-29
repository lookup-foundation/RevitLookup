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
///     Represents a paragraph, a heading, or a list item in the notes of a release.
/// </summary>
/// <param name="Kind">The look of the block.</param>
/// <param name="Parts">The text with its links.</param>
internal sealed record NoteBlock(NoteKind Kind, IReadOnlyList<NotePart> Parts)
{
    /// <summary>
    ///     Gets a value indicating whether the block is a heading.
    /// </summary>
    public bool IsHeading => Kind is NoteKind.Heading;

    /// <summary>
    ///     Gets a value indicating whether the block is a list item.
    /// </summary>
    public bool IsBullet => Kind is NoteKind.Bullet;
}
