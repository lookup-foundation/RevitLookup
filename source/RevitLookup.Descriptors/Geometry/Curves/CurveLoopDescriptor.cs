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

using System.Collections;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Geometry.Curves;

#if REVIT2023_OR_GREATER
internal sealed class CurveLoopDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>, IDescriptorEnumerator, IDescriptorMeasurer, IDescriptorPreviewer
#else
internal sealed class CurveLoopDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorEnumerator, IDescriptorMeasurer, IDescriptorPreviewer
#endif
{
    private readonly CurveLoop _curveLoop;

    public CurveLoopDescriptor(CurveLoop curveLoop)
    {
        _curveLoop = curveLoop;
        Quantity = (curveLoop.GetExactLength(), SpecTypeId.Length);
    }

    /// <inheritdoc />
    public IEnumerator Enumerator => _curveLoop.GetEnumerator();

    /// <inheritdoc />
    public bool IsEmpty => _curveLoop.NumberOfCurves() == 0;

    /// <inheritdoc />
    public (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; }

    /// <inheritdoc />
    public PreviewSource? GetPreviewSource()
    {
        return _curveLoop.GetExactLength() > ShapeSource.MinimumSize ? new ShapeSource(_curveLoop) : null;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(CurveLoop.Dispose)).Disable();
#if REVIT2022_OR_GREATER

        configuration.Extension(nameof(BoundaryValidation.IsValidHorizontalBoundary)).Register(() => BoundaryValidation.IsValidHorizontalBoundary([_curveLoop]));
#endif
#if REVIT2023_OR_GREATER
        configuration.Extension(nameof(BoundaryValidation.IsValidBoundaryOnSketchPlane)).NotSupported();
#endif
    }
#if REVIT2023_OR_GREATER

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Extension(nameof(BoundaryValidation.IsValidBoundaryOnView)).Register(context => Variants.ForActiveView(context, view => BoundaryValidation.IsValidBoundaryOnView(context, view.Id, [_curveLoop])));
    }
#endif
}
