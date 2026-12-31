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

namespace System.Windows.Media;

/// <summary>A color with transparency.</summary>
public struct Color
{
    public byte A { get; set; }
    public byte R { get; set; }
    public byte G { get; set; }
    public byte B { get; set; }

    public static Color FromArgb(byte a, byte r, byte g, byte b)
    {
        return new Color { A = a, R = r, G = g, B = b };
    }

    public override string ToString()
    {
        return $"#{A:X2}{R:X2}{G:X2}{B:X2}";
    }
}

/// <summary>A fill with one color.</summary>
public sealed class SolidColorBrush(Color color)
{
    public Color Color => color;
    public double Opacity { get; init; } = 1;

    public override string ToString()
    {
        return $"{Color}";
    }
}
