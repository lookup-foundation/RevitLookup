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

using Autodesk.Revit.DB.DirectContext3D;

namespace RevitLookup.Descriptors.Elements;

internal sealed class CategoryDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    private readonly Category _category;

    public CategoryDescriptor(Category category)
    {
        _category = category;
        Name = category.Name;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Category.Dispose)).Disable();
        configuration.Member(nameof(Category.GetGraphicsStyle)).Resolve(() => ForGraphicsStyleTypes(_category.GetGraphicsStyle));
        configuration.Member(nameof(Category.GetLinePatternId)).Resolve(() => ForGraphicsStyleTypes(_category.GetLinePatternId));
        configuration.Member(nameof(Category.GetLineWeight)).Resolve(() => ForGraphicsStyleTypes(_category.GetLineWeight));

        configuration.Extension(nameof(DirectContext3DDocumentUtils.IsADirectContext3DHandleCategory)).Register(() => DirectContext3DDocumentUtils.IsADirectContext3DHandleCategory(_category.Id));
        configuration.Extension(nameof(ParameterFilterUtilities.GetAllFilterableCategories)).AsStatic().Register(ParameterFilterUtilities.GetAllFilterableCategories);
#if !REVIT2023_OR_GREATER
        configuration.Extension("BuiltInCategory").Register(() => (BuiltInCategory)_category.Id.IntegerValue);
#endif
#if REVIT2024_OR_GREATER
        configuration.Extension("SetSSEPointVisibility").Map(nameof(SSEPointVisibilitySettings.SetVisibility)).NotSupported();
#endif
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member("AllowsVisibilityControl").Resolve(context => Variants.ForActiveView(context, _category.get_AllowsVisibilityControl));
        configuration.Member("Visible").Resolve(context => Variants.ForActiveView(context, _category.get_Visible));

        configuration.Extension(nameof(ParameterFilterUtilities.GetFilterableParametersInCommon)).Register(context => ParameterFilterUtilities.GetFilterableParametersInCommon(context, [_category.Id]));
        configuration.Extension("GetElements").Register(context => new FilteredElementCollector(context).WhereElementIsNotElementType().OfCategoryId(_category.Id).ToElements());

        if (DirectContext3DDocumentUtils.IsADirectContext3DHandleCategory(_category.Id))
        {
            configuration.Extension(nameof(DirectContext3DDocumentUtils.GetDirectContext3DHandleInstances)).Register(context => DirectContext3DDocumentUtils.GetDirectContext3DHandleInstances(context, _category.Id));
            configuration.Extension(nameof(DirectContext3DDocumentUtils.GetDirectContext3DHandleTypes)).Register(context => DirectContext3DDocumentUtils.GetDirectContext3DHandleTypes(context, _category.Id));
        }
#if REVIT2024_OR_GREATER

        configuration.Extension("GetSSEPointVisibility").Register(context => SSEPointVisibilitySettings.GetVisibility(context, _category.Id));
#endif
    }

    private static IVariant ForGraphicsStyleTypes<TResult>(Func<GraphicsStyleType, TResult> resolve)
    {
        return Variants.Values<TResult>(2)
            .Add(resolve(GraphicsStyleType.Cut), "Cut")
            .Add(resolve(GraphicsStyleType.Projection), "Projection");
    }
}
