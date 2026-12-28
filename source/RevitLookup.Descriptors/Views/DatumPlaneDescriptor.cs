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

using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Views;

internal sealed class DatumPlaneDescriptor(DatumPlane datumPlane) : ElementDescriptor(datumPlane)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(DatumPlane.Dispose)).Disable();
        configuration.Member(nameof(DatumPlane.CanBeVisibleInView)).Resolve(() => Variants.ForEach(CollectViews(), static view => view.Name, datumPlane.CanBeVisibleInView));
        configuration.Member(nameof(DatumPlane.GetPropagationViews)).Resolve(ResolveGetPropagationViews);
        configuration.Member(nameof(DatumPlane.GetDatumExtentTypeInView)).Resolve(() => ForDatumEnds(datumPlane.GetDatumExtentTypeInView));
        configuration.Member(nameof(DatumPlane.HasBubbleInView)).Resolve(() => ForDatumEnds(datumPlane.HasBubbleInView));
        configuration.Member(nameof(DatumPlane.IsBubbleVisibleInView)).Resolve(() => ForDatumEnds(datumPlane.IsBubbleVisibleInView));
        configuration.Member(nameof(DatumPlane.GetLeader)).Resolve(() => ForDatumEnds(datumPlane.GetLeader));
        configuration.Member(nameof(DatumPlane.GetCurvesInView)).Resolve(ResolveGetCurvesInView);
        return;

        IVariant ResolveGetPropagationViews()
        {
            var views = CollectViews().Where(datumPlane.CanBeVisibleInView).ToArray();
            return Variants.ForEach(views, static view => view.Name, datumPlane.GetPropagationViews);
        }

        IVariant ResolveGetCurvesInView()
        {
            var activeView = datumPlane.Document.ActiveView;
            if (activeView is null)
            {
                return Variants.Empty<IList<Curve>>();
            }

            return Variants.Values<IList<Curve>>(2)
                .Add(datumPlane.GetCurvesInView(DatumExtentType.Model, activeView), "Model, Active view")
                .Add(datumPlane.GetCurvesInView(DatumExtentType.ViewSpecific, activeView), "ViewSpecific, Active view");
        }
    }

    private View[] CollectViews()
    {
        return new FilteredElementCollector(datumPlane.Document)
            .WhereElementIsNotElementType()
            .OfClass(typeof(View))
            .Cast<View>()
            .ToArray();
    }

    private IVariant ForDatumEnds<TResult>(Func<DatumEnds, View, TResult> resolve)
    {
        var activeView = datumPlane.Document.ActiveView;
        if (activeView is null)
        {
            return Variants.Empty<TResult>();
        }

        (DatumEnds End, string Name)[] ends = [(DatumEnds.End0, "End 0"), (DatumEnds.End1, "End 1")];
        return Variants.ForEach(ends, static item => $"{item.Name}, Active view", item => resolve(item.End, activeView));
    }
}
