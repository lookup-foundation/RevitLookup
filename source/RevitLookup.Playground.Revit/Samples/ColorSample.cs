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

using System.Windows.Media;
using Bogus;
using Color = Autodesk.Revit.DB.Color;
using MediaColor = System.Windows.Media.Color;

namespace Autodesk.RevitSamples;

/// <summary>The colors of Revit, and the colors and the brushes of WPF with transparency.</summary>
public class ColorSample : NumberSample
{
    private const int PaletteSize = 24;

    internal ColorSample(string name, Faker faker) : base(name, faker)
    {
        var bytes = faker.Random.Bytes(3);

        Opaque = new Color(bytes[0], bytes[1], bytes[2]);
        SolidBrush = new SolidColorBrush(MediaColor.FromArgb(255, bytes[0], bytes[1], bytes[2]));
        TranslucentBrush = new SolidColorBrush(MediaColor.FromArgb(255, bytes[0], bytes[1], bytes[2])) { Opacity = 0.5 };
        FrozenBrush = new SolidColorBrush(MediaColor.FromArgb(255, bytes[0], bytes[1], bytes[2]));
        FrozenBrush.Freeze();
        GradientBrush = new LinearGradientBrush(MediaColor.FromArgb(255, bytes[0], bytes[1], bytes[2]), Transparent, angle: 90);
        SemiTransparent = MediaColor.FromArgb(128, bytes[0], bytes[1], bytes[2]);
        Palette = [..Enumerable.Range(0, PaletteSize).Select(_ => faker.Random.Bytes(3)).Select(static color => new Color(color[0], color[1], color[2]))];
    }

    public Color Opaque { get; }
    public Color Black => new(0, 0, 0);
    public Color White => new(255, 255, 255);
    public MediaColor SemiTransparent { get; }
    public MediaColor Transparent => MediaColor.FromArgb(0, 255, 255, 255);
    public SolidColorBrush SolidBrush { get; }
    public SolidColorBrush TranslucentBrush { get; }
    public SolidColorBrush FrozenBrush { get; }
    public LinearGradientBrush GradientBrush { get; }
    public Color? MissingColor => null;
    public Color InvalidColor => Color.InvalidColorValue;
    public IReadOnlyList<Color> Palette { get; }
}
