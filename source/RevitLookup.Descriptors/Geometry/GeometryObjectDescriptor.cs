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

namespace RevitLookup.Descriptors.Geometry;

internal sealed class GeometryObjectDescriptor : Descriptor, IDescriptorConfigurator
{
    private readonly GeometryObject _geometryObject;

    public GeometryObjectDescriptor(GeometryObject geometryObject)
    {
        _geometryObject = geometryObject;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(GeometryObject.Dispose)).Disable();
#if REVIT2022_OR_GREATER

        configuration.Extension(nameof(ExternallyTaggedGeometryValidation.IsNonSolid)).Register(() => ExternallyTaggedGeometryValidation.IsNonSolid(_geometryObject));
        configuration.Extension(nameof(ExternallyTaggedGeometryValidation.IsSolid)).Register(() => ExternallyTaggedGeometryValidation.IsSolid(_geometryObject));
#endif
#if REVIT2024_OR_GREATER
        configuration.Extension(nameof(ExternallyTaggedGeometryValidation.LacksSubnodes)).Register(() => ExternallyTaggedGeometryValidation.LacksSubnodes(_geometryObject));
#endif
    }
}
