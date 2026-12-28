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
using Avalonia.Media;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a text and its place in a drawing.
/// </summary>
/// <param name="Text">The text with its size.</param>
/// <param name="Position">The top left corner of the text.</param>
internal readonly record struct DrawingLabel(FormattedText Text, Point Position)
{
    /// <summary>
    ///     Gets the rectangle of the text.
    /// </summary>
    public Rect Bounds => new(Position, new Size(Text.Width, Text.Height));
}
