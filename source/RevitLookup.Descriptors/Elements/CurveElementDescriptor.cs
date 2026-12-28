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

namespace RevitLookup.Descriptors.Elements;

internal sealed class CurveElementDescriptor(CurveElement curveElement) : ElementDescriptor(curveElement)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(CurveElement.Dispose)).Disable();
        configuration.Member(nameof(CurveElement.GetAdjoinedCurveElements)).Resolve(ResolveGetAdjoinedCurveElements);
        configuration.Member(nameof(CurveElement.HasTangentLocks)).Resolve(ResolveHasTangentLocks);
        configuration.Member(nameof(CurveElement.GetTangentLock)).Resolve(ResolveGetTangentLock);
        configuration.Member(nameof(CurveElement.HasTangentJoin)).Resolve(() => ForAdjoinedCurveElements(curveElement.HasTangentJoin));
        configuration.Member(nameof(CurveElement.IsAdjoinedCurveElement)).Resolve(() => ForAdjoinedCurveElements(curveElement.IsAdjoinedCurveElement));

        configuration.Extension(nameof(CurveByPointsUtils.GetHostFace)).Register(() => CurveByPointsUtils.GetHostFace(curveElement));
        configuration.Extension(nameof(CurveByPointsUtils.GetProjectionType)).Register(() => CurveByPointsUtils.GetProjectionType(curveElement));
        configuration.Extension(nameof(CurveByPointsUtils.GetSketchOnSurface)).Register(() => CurveByPointsUtils.GetSketchOnSurface(curveElement));
        configuration.Extension(nameof(CurveByPointsUtils.SetProjectionType)).NotSupported();
        configuration.Extension(nameof(CurveByPointsUtils.SetSketchOnSurface)).NotSupported();
        configuration.Extension(nameof(CurveByPointsUtils.CreateArcThroughPoints)).NotSupported();
        configuration.Extension(nameof(CurveByPointsUtils.CreateRectangle)).NotSupported();
        return;

        IVariant ResolveGetAdjoinedCurveElements()
        {
            return Variants.Values<ISet<ElementId>>(2)
                .Add(curveElement.GetAdjoinedCurveElements(0), "Point 0")
                .Add(curveElement.GetAdjoinedCurveElements(1), "Point 1");
        }

        IVariant ResolveHasTangentLocks()
        {
            var hasStartLocks = curveElement.HasTangentLocks(0);
            var hasEndLocks = curveElement.HasTangentLocks(1);

            return Variants.Values<bool>(2)
                .Add(hasStartLocks, $"Point 0: {hasStartLocks}")
                .Add(hasEndLocks, $"Point 1: {hasEndLocks}");
        }

        IVariant ResolveGetTangentLock()
        {
            var joins = GetAdjoinedCurveElements().Where(adjoined => curveElement.HasTangentJoin(adjoined.End, adjoined.Id)).ToArray();
            return Variants.ForEach(joins, static join => $"Point {join.End}, {join.Id}", join => curveElement.GetTangentLock(join.End, join.Id));
        }
    }

    private IVariant ForAdjoinedCurveElements(Func<int, ElementId, bool> resolve)
    {
        return Variants.ForEach(GetAdjoinedCurveElements(), static adjoined => $"Point {adjoined.End}, {adjoined.Id}", adjoined => resolve(adjoined.End, adjoined.Id));
    }

    private (int End, ElementId Id)[] GetAdjoinedCurveElements()
    {
        var startElements = curveElement.GetAdjoinedCurveElements(0).Select(static id => (0, id));
        var endElements = curveElement.GetAdjoinedCurveElements(1).Select(static id => (1, id));

        return startElements.Concat(endElements).ToArray();
    }
}
