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

internal sealed class ColorDescriptor : Descriptor, IDescriptorConfigurator
{
    private readonly Color _color;

    public ColorDescriptor(Color color)
    {
        _color = color;
        Name = color.IsValid ? $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}" : "The color represents uninitialized/invalid value";
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Color.Dispose)).Disable();
        configuration.AddColorNotations(() => DrawingColor.FromArgb(_color.Red, _color.Green, _color.Blue));
    }
}
