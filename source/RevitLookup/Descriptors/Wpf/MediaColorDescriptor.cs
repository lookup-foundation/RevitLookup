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

using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Descriptors.Appearance;
using DrawingColor = System.Drawing.Color;
using MediaColor = System.Windows.Media.Color;

namespace RevitLookup.Descriptors.Wpf;

internal sealed class MediaColorDescriptor : Descriptor, IDescriptorConfigurator
{
    private readonly DrawingColor _color;

    public MediaColorDescriptor(MediaColor color)
    {
        _color = DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
        Name = ColorFormatter.ToHexCode(_color);
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.AddColorNotations(() => _color);
    }
}
