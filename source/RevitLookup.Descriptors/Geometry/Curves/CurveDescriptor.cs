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

namespace RevitLookup.Descriptors.Geometry.Curves;

internal sealed class CurveDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorMeasurer, IDescriptorPreviewer
{
    private readonly Curve _curve;

    public CurveDescriptor(Curve curve)
    {
        _curve = curve;
        if (curve.IsBound || curve.IsCyclic)
        {
            Quantity = (curve.Length, SpecTypeId.Length);
        }
    }

    /// <inheritdoc />
    public (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; }

    /// <inheritdoc />
    public PreviewSource? GetPreviewSource()
    {
        return (_curve.IsBound || _curve.IsCyclic) && _curve.ApproximateLength > ShapeSource.MinimumSize ? new ShapeSource(_curve) : null;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Curve.Dispose)).Disable();
        configuration.Member(nameof(Curve.GetEndPoint)).Resolve(() => Variants.ForEnds(_curve.GetEndPoint));
        configuration.Member(nameof(Curve.GetEndParameter)).Resolve(() => Variants.ForEnds(_curve.GetEndParameter));
        configuration.Member(nameof(Curve.GetEndPointReference)).Resolve(() => Variants.ForEnds(_curve.GetEndPointReference));
        configuration.Member(nameof(Curve.Evaluate)).Resolve(ResolveEvaluate);
        return;

        IVariant ResolveEvaluate()
        {
            var startParameter = _curve.GetEndParameter(0);
            var endParameter = _curve.GetEndParameter(1);
            var centerParameter = (startParameter + endParameter) / 2;

            return Variants.Values<XYZ>(3)
                .Add(() => _curve.Evaluate(startParameter, normalized: false), $"Start parameter {Math.Round(startParameter, 3)}")
                .Add(() => _curve.Evaluate(centerParameter, normalized: false), $"Center parameter {Math.Round(centerParameter, 3)}")
                .Add(() => _curve.Evaluate(endParameter, normalized: false), $"End parameter {Math.Round(endParameter, 3)}");
        }
    }
}
