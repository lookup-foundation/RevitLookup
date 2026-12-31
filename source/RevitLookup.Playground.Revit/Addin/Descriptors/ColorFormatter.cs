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

using DrawingColor = System.Drawing.Color;

namespace RevitLookup.Descriptors.Appearance;

/// <summary>
///     Formats a color for the classes of the add-in that the emulator compiles.
/// </summary>
internal static class ColorFormatter
{
    /// <summary>
    ///     Formats a color as a hexadecimal code, for example <c>#0A141E</c>.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The code. The code of a translucent color starts with its alpha channel, for example <c>#800A141E</c>.</returns>
    public static string ToHexCode(DrawingColor color)
    {
        return color.A is byte.MaxValue ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }
}
