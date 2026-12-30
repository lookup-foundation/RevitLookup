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

using Autodesk.Revit.DB.Electrical;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Systems;

internal sealed class WireDescriptor(Wire wire) : ElementDescriptor(wire)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Wire.Dispose)).Disable();
        configuration.Member(nameof(Wire.GetVertex)).Resolve(() => Variants.ForRange("Vertex", wire.NumberOfVertices, wire.GetVertex));
    }
}
