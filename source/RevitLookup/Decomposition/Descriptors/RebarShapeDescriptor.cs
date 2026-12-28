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

using Autodesk.Revit.DB.Structure;
using LookupEngine.Abstractions.Configuration;

namespace RevitLookup.Decomposition.Descriptors;

/// <summary>
///     Represents the <see cref="Autodesk.Revit.DB.Structure.RebarShape" /> exposed to LookupEngine.
/// </summary>
/// <param name="rebarShape">The rebar shape to expose.</param>
public sealed class RebarShapeDescriptor(RebarShape rebarShape) : ElementDescriptor(rebarShape), IDescriptorConfigurator<Document>
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(RebarShape.Dispose)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Extension("GetAllParameters").Register(RebarShapeParameters.GetAllRebarShapeParameters);
    }
}
