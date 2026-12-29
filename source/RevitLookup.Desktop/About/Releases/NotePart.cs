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
///     Represents a part of a block with one look.
/// </summary>
/// <param name="Text">The text without the Markdown.</param>
internal sealed record NotePart(string Text)
{
    /// <summary>
    ///     Gets or initializes a value indicating whether the text is bold.
    /// </summary>
    public bool IsStrong { get; init; }

    /// <summary>
    ///     Gets or initializes the address that the text opens, or <see langword="null" /> for a text without a link.
    /// </summary>
    public Uri? Link { get; init; }
}
