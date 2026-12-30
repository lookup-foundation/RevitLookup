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

using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Geometry.Solids;

internal sealed class SolidDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorMeasurer, IDescriptorPreviewer
{
    private readonly Solid _solid;

    public SolidDescriptor(Solid solid)
    {
        _solid = solid;
        Quantity = (solid.Volume, SpecTypeId.Volume);
    }

    /// <inheritdoc />
    public (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; }

    /// <inheritdoc />
    public PreviewSource? GetPreviewSource()
    {
        return SolidUtils.IsValidForTessellation(_solid) ? new ShapeSource(_solid) : null;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Solid.Dispose)).Disable();

        configuration.Extension(nameof(SolidUtils.SplitVolumes)).Register(() => SolidUtils.SplitVolumes(_solid));
        configuration.Extension(nameof(SolidUtils.IsValidForTessellation)).Register(() => SolidUtils.IsValidForTessellation(_solid));
        configuration.Extension(nameof(SolidUtils.TessellateSolidOrShell)).Register(ResolveTessellateSolidOrShell);
        configuration.Extension(nameof(SolidUtils.Clone)).Defer(() => SolidUtils.Clone(_solid));
        configuration.Extension(nameof(SolidUtils.CreateTransformed)).NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateBlendGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateExtrusionGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateFixedReferenceSweptGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateLoftGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateRevolvedGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateSweptBlendGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(GeometryCreationUtilities.CreateSweptGeometry)).AsStatic().NotSupported();
        configuration.Extension(nameof(BooleanOperationsUtils.CutWithHalfSpace)).NotSupported();
        configuration.Extension(nameof(BooleanOperationsUtils.CutWithHalfSpaceModifyingOriginalSolid)).NotSupported();
        configuration.Extension(nameof(BooleanOperationsUtils.ExecuteBooleanOperation)).NotSupported();
        configuration.Extension(nameof(BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid)).NotSupported();
#if REVIT2026_OR_GREATER
        configuration.Extension(nameof(SolidUtils.ComputeIsGeometricallyClosed)).Register(() => SolidUtils.ComputeIsGeometricallyClosed(_solid));
        configuration.Extension(nameof(SolidUtils.ComputeIsTopologicallyClosed)).Register(() => SolidUtils.ComputeIsTopologicallyClosed(_solid));
#endif
        return;

        IVariant ResolveTessellateSolidOrShell()
        {
            return Variants.Values<TriangulatedSolidOrShell>(2)
                .Add(() => SolidUtils.TessellateSolidOrShell(_solid, new SolidOrShellTessellationControls { LevelOfDetail = 0 }), "Coarse")
                .Add(() => SolidUtils.TessellateSolidOrShell(_solid, new SolidOrShellTessellationControls { LevelOfDetail = 1 }), "Fine");
        }
    }
}
