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

using Autodesk.Revit.DB.Analysis;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Views;

internal sealed class ViewDescriptor(View view) : ElementDescriptor(view)
{
    private (ElementId Id, string Name)[] Filters => field ??= view.GetFilters().Select(filterId => (filterId, view.Document.GetElement(filterId)?.Name ?? $"ID{filterId}")).ToArray();

    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(View.Dispose)).Disable();

        configuration.Member(nameof(View.CanCategoryBeHidden)).Defer(() => Variants.ForCategories(view.Document, view.CanCategoryBeHidden));
        configuration.Member(nameof(View.CanCategoryBeHiddenTemporary)).Defer(() => Variants.ForCategories(view.Document, view.CanCategoryBeHiddenTemporary));
        configuration.Member(nameof(View.IsCategoryOverridable)).Defer(() => Variants.ForCategories(view.Document, view.IsCategoryOverridable));
        configuration.Member(nameof(View.GetCategoryHidden)).Resolve(() => Variants.ForCategories(view.Document, view.GetCategoryHidden));
        configuration.Member(nameof(View.GetCategoryOverrides)).Resolve(() => Variants.ForCategories(view.Document, view.GetCategoryOverrides));
#if REVIT2022_OR_GREATER
        configuration.Member(nameof(View.GetColorFillSchemeId)).Resolve(() => Variants.ForCategories(view.Document, view.GetColorFillSchemeId));
#endif
        configuration.Member(nameof(View.GetIsFilterEnabled)).Resolve(() => ForFilters(view.GetIsFilterEnabled));
        configuration.Member(nameof(View.GetFilterOverrides)).Resolve(() => ForFilters(view.GetFilterOverrides));
        configuration.Member(nameof(View.GetFilterVisibility)).Resolve(() => ForFilters(view.GetFilterVisibility));
        configuration.Member(nameof(View.IsFilterApplied)).Resolve(() => ForFilters(view.IsFilterApplied));
        configuration.Member(nameof(View.GetWorksetVisibility)).Resolve(() => ForUserWorksets(view.GetWorksetVisibility));
        configuration.Member(nameof(View.IsWorksetVisible)).Resolve(() => ForUserWorksets(view.IsWorksetVisible));
        configuration.Member(nameof(View.CanViewBeDuplicated)).Resolve(() => Variants.ForEnum<ViewDuplicateOption, bool>(view.CanViewBeDuplicated));
        configuration.Member(nameof(View.IsInTemporaryViewMode)).Resolve(() => Variants.ForEnum<TemporaryViewMode, bool>(view.IsInTemporaryViewMode));
        configuration.Member(nameof(View.SupportsWorksharingDisplayMode)).Resolve(() => Variants.ForEnum<WorksharingDisplayMode, bool>(view.SupportsWorksharingDisplayMode));
        configuration.Member(nameof(View.IsValidViewTemplate)).Resolve(ResolveIsValidViewTemplate);

        configuration.Extension("GetInstances").Register(() => new FilteredElementCollector(view.Document, view.Id).WhereElementIsNotElementType().ToElements());
        configuration.Extension(nameof(SpatialFieldManager.GetSpatialFieldManager)).Register(() => SpatialFieldManager.GetSpatialFieldManager(view));
        configuration.Extension(nameof(ReferenceableViewUtils.GetReferencedViewId)).Register(() => ReferenceableViewUtils.GetReferencedViewId(view.Document, view.Id));
        configuration.Extension(nameof(ReferenceableViewUtils.ChangeReferencedView)).NotSupported();
        configuration.Extension(nameof(ElementTransformUtils.GetTransformFromViewToView)).NotSupported();
#if REVIT2024_OR_GREATER
        configuration.Extension(nameof(DetailElementOrderUtils.GetDrawOrderForDetails)).NotSupported();
#endif
        return;

        IVariant ResolveIsValidViewTemplate()
        {
            var templates = new FilteredElementCollector(view.Document)
                .WhereElementIsNotElementType()
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(static candidate => candidate.IsTemplate)
                .ToArray();

            return Variants.ForEach(templates, static template => template.Name, template => view.IsValidViewTemplate(template.Id));
        }
    }

    private IVariant ForFilters<TResult>(Func<ElementId, TResult> resolve)
    {
        return Variants.ForEach(Filters, static filter => filter.Name, filter => resolve(filter.Id));
    }

    private IVariant ForUserWorksets<TResult>(Func<WorksetId, TResult> resolve)
    {
        var worksets = new FilteredWorksetCollector(view.Document).OfKind(WorksetKind.UserWorkset).ToArray();
        return Variants.ForEach(worksets, static workset => workset.Name, workset => resolve(workset.Id));
    }
}
