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
using Autodesk.Revit.DB.ExtensibleStorage;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Descriptors.Storage;
#if REVIT2024_OR_GREATER
using Autodesk.Revit.DB.Structure;
#endif
#if REVIT2026_OR_GREATER
using Autodesk.Revit.DB.ExternalData;
#endif

namespace RevitLookup.Descriptors.Elements;

internal class ElementDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorAnnotator, IDescriptorPreviewer
{
    private readonly Element _element;

    public ElementDescriptor(Element element)
    {
        _element = element;
        Name = GetTitle(element);
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Aliases => [_element.Id.ToString()];

    /// <inheritdoc />
    /// <value>The mark of the element, or its ID if the mark is empty.</value>
    public string RowText => _element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString() is { Length: > 0 } mark ? mark : _element.Id.ToString();

    /// <inheritdoc />
    public string? Summary => null;

    /// <summary>
    ///     Returns the name of an element without its ID.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The title of a view with its type, for example <c>Floor Plan: Level 1</c>, or the name of another element. The name can be empty.</returns>
    /// <remarks>Views of different types can have the same name.</remarks>
    public static string GetName(Element element)
    {
        return element is View view ? view.Title : element.Name;
    }

    /// <summary>
    ///     Returns the name of an element with its ID.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The title, for example <c>Level 1, ID311</c>, or only the ID if the name is empty.</returns>
    public static string GetTitle(Element element)
    {
        var name = GetName(element);
        return name.Length == 0 ? $"ID{element.Id}" : $"{name}, ID{element.Id}";
    }

    /// <summary>
    ///     Returns the name of an element with its ID.
    /// </summary>
    /// <param name="document">The document of the element.</param>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The title, or only the ID if the document doesn't contain the element.</returns>
    public static string GetTitle(Document document, ElementId elementId)
    {
        return document.GetElement(elementId) is { } element ? GetTitle(element) : $"ID{elementId}";
    }

    /// <inheritdoc />
    public virtual PreviewSource? GetPreviewSource()
    {
        return _element.get_BoundingBox(null) is { } box ? new DimensionsSource(box) : null;
    }

    /// <inheritdoc />
    public virtual void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Element.Dispose)).Disable();
        configuration.Member(nameof(Element.CanBeHidden)).Resolve(() => Variants.ForActiveView(_element.Document, _element.CanBeHidden));
        configuration.Member(nameof(Element.IsHidden)).Resolve(() => Variants.ForActiveView(_element.Document, _element.IsHidden));
        configuration.Member(nameof(Element.GetDependentElements)).Resolve(() => _element.GetDependentElements(null));
        configuration.Member(nameof(Element.GetMaterialIds)).Resolve(ResolveGetMaterialIds);
        configuration.Member(nameof(Element.GetMaterialArea)).Resolve(ResolveGetMaterialArea);
        configuration.Member(nameof(Element.GetMaterialVolume)).Resolve(ResolveGetMaterialVolume);
        configuration.Member(nameof(Element.GetEntity)).Resolve(ResolveGetEntity);
        configuration.Member(nameof(Element.GetPhaseStatus)).Resolve(() => Variants.ForPhases(_element.Document, _element.GetPhaseStatus));
        configuration.Member(nameof(Element.IsPhaseCreatedValid)).Resolve(() => Variants.ForPhases(_element.Document, _element.IsPhaseCreatedValid));
        configuration.Member(nameof(Element.IsPhaseDemolishedValid)).Resolve(() => Variants.ForPhases(_element.Document, _element.IsPhaseDemolishedValid));
#if REVIT2022_OR_GREATER
        configuration.Member(nameof(Element.IsDemolishedPhaseOrderValid)).Resolve(() => Variants.ForPhases(_element.Document, _element.IsDemolishedPhaseOrderValid));
        configuration.Member(nameof(Element.IsCreatedPhaseOrderValid)).Resolve(() => Variants.ForPhases(_element.Document, _element.IsCreatedPhaseOrderValid));
#endif
        configuration.Member("BoundingBox").Resolve(ResolveBoundingBox);
        configuration.Member("Geometry").Resolve(() => ResolveGeometry(_element.get_Geometry, computeReferences: true));

        ConfigureExtensions(configuration);
        return;

        IVariant ResolveGetMaterialIds()
        {
            return Variants.Values<ICollection<ElementId>>(2)
                .Add(() => _element.GetMaterialIds(returnPaintMaterials: true), "Paint materials")
                .Add(() => _element.GetMaterialIds(returnPaintMaterials: false), "Geometry and compound structure materials");
        }

        IVariant ResolveGetMaterialArea()
        {
            var geometryMaterials = _element.GetMaterialIds(returnPaintMaterials: false).Select(static materialId => (Id: materialId, IsPaint: false));
            var paintMaterials = _element.GetMaterialIds(returnPaintMaterials: true).Select(static materialId => (Id: materialId, IsPaint: true));

            return Variants.ForEach(
                geometryMaterials.Concat(paintMaterials).ToArray(),
                material => material.IsPaint ? $"{GetMaterialName(material.Id)}, paint" : GetMaterialName(material.Id),
                material => _element.GetMaterialArea(material.Id, material.IsPaint));
        }

        IVariant ResolveGetMaterialVolume()
        {
            return Variants.ForEach(_element.GetMaterialIds(returnPaintMaterials: false).ToArray(), GetMaterialName, _element.GetMaterialVolume);
        }

        string GetMaterialName(ElementId materialId)
        {
            return _element.Document.GetElement(materialId)?.Name ?? $"ID{materialId}";
        }

        IVariant ResolveGetEntity()
        {
            using var accessScope = SchemaAccessScope.Open();

            var entities = Schema.ListSchemas()
                .Select(schema => (Schema: schema, Entity: _element.GetEntity(schema)))
                .Where(static item => item.Entity.IsValid())
                .ToArray();

            return Variants.ForEach(entities, static item => item.Schema.SchemaName, static item => item.Entity);
        }

        IVariant ResolveBoundingBox()
        {
            var variants = Variants.Values<BoundingBoxXYZ>(2).Add(() => _element.get_BoundingBox(null), "Model");
            var activeView = _element.Document.ActiveView;

            return activeView is null ? variants : variants.Add(() => _element.get_BoundingBox(activeView), "Active view");
        }
    }

    /// <summary>
    ///     Resolves the geometry of the element for the active view and for each detail level.
    /// </summary>
    /// <param name="resolve">A function that returns the geometry for the specified options.</param>
    /// <param name="computeReferences"><see langword="true" /> to compute the references of the geometry; otherwise, <see langword="false" />.</param>
    /// <returns>The geometry without the hidden objects and with them.</returns>
    protected IVariant ResolveGeometry(Func<Options, GeometryElement?> resolve, bool computeReferences)
    {
        var detailLevels = Enum.GetValues<ViewDetailLevel>();
        var variants = Variants.Values<GeometryElement>((detailLevels.Length + 1) * 2);

        if (_element.Document.ActiveView is { } activeView)
        {
            variants.Add(() => resolve(new Options { View = activeView, ComputeReferences = computeReferences }), "Active view");
            variants.Add(() => resolve(new Options { View = activeView, ComputeReferences = computeReferences, IncludeNonVisibleObjects = true }), "Active view, including non-visible objects");
        }

        foreach (var detailLevel in detailLevels)
        {
            variants.Add(() => resolve(new Options { DetailLevel = detailLevel, ComputeReferences = computeReferences }), $"Model, {detailLevel} detail level");
        }

        foreach (var detailLevel in detailLevels)
        {
            variants.Add(() => resolve(new Options { DetailLevel = detailLevel, ComputeReferences = computeReferences, IncludeNonVisibleObjects = true }), $"Model, {detailLevel} detail level, including non-visible objects");
        }

        return variants;
    }

    /// <summary>
    ///     Registers an extension with a condition that Revit rejects for some kinds of elements.
    /// </summary>
    /// <param name="configuration">The configuration of the members.</param>
    /// <param name="name">The name of the extension.</param>
    /// <param name="condition">The condition to check.</param>
    /// <returns><see langword="true" /> if the element meets the condition; otherwise, <see langword="false" />.</returns>
    /// <remarks>An exception of <paramref name="condition" /> has the meaning of <see langword="false" />.</remarks>
    protected static bool RegisterCondition(IMemberConfigurator configuration, string name, Func<bool> condition)
    {
        bool isMet;

        try
        {
            isMet = condition.Invoke();
        }
        catch (Exception)
        {
            isMet = false;
        }

        configuration.Extension(name).Register(() => isMet);

        return isMet;
    }

    private void ConfigureExtensions(IMemberConfigurator configuration)
    {
        configuration.Extension(nameof(JoinGeometryUtils.GetJoinedElements)).Register(() => JoinGeometryUtils.GetJoinedElements(_element.Document, _element));
        configuration.Extension(nameof(SolidSolidCutUtils.GetCuttingSolids)).Register(() => SolidSolidCutUtils.GetCuttingSolids(_element));
        configuration.Extension(nameof(SolidSolidCutUtils.GetSolidsBeingCut)).Register(() => SolidSolidCutUtils.GetSolidsBeingCut(_element));
        configuration.Extension(nameof(SolidSolidCutUtils.IsAllowedForSolidCut)).Register(() => SolidSolidCutUtils.IsAllowedForSolidCut(_element));
        configuration.Extension(nameof(SolidSolidCutUtils.IsElementFromAppropriateContext)).Register(() => SolidSolidCutUtils.IsElementFromAppropriateContext(_element));
        configuration.Extension(nameof(WorksharingUtils.GetCheckoutStatus)).Register(() => WorksharingUtils.GetCheckoutStatus(_element.Document, _element.Id));
        configuration.Extension(nameof(WorksharingUtils.GetWorksharingTooltipInfo)).Register(() => WorksharingUtils.GetWorksharingTooltipInfo(_element.Document, _element.Id));
        configuration.Extension(nameof(WorksharingUtils.GetModelUpdatesStatus)).Register(() => WorksharingUtils.GetModelUpdatesStatus(_element.Document, _element.Id));
        configuration.Extension("IsValidForCreateParts").Register(() => PartUtils.AreElementsValidForCreateParts(_element.Document, [_element.Id]));
        configuration.Extension(nameof(DirectContext3DDocumentUtils.IsADirectContext3DHandleInstance)).Register(() => DirectContext3DDocumentUtils.IsADirectContext3DHandleInstance(_element.Document, _element.Id));
        configuration.Extension(nameof(DirectContext3DDocumentUtils.IsADirectContext3DHandleType)).Register(() => DirectContext3DDocumentUtils.IsADirectContext3DHandleType(_element.Document, _element.Id));
        configuration.Extension("IsCategorySupportedByElementIntersectsFilter").Register(() => ElementIntersectsFilter.IsCategorySupported(_element));
        configuration.Extension("IsSupportedByElementIntersectsFilter").Register(() => ElementIntersectsFilter.IsElementSupported(_element));
        configuration.Extension("ExportId").Register(() => ExportUtils.GetExportId(_element.Document, _element.Id));
        configuration.Extension(nameof(ExternalFileUtils.GetExternalFileReference)).Register(() => ExternalFileUtils.GetExternalFileReference(_element.Document, _element.Id));
        configuration.Extension(nameof(ExternalFileUtils.IsExternalFileReference)).Register(() => ExternalFileUtils.IsExternalFileReference(_element.Document, _element.Id));
        configuration.Extension(nameof(InstanceVoidCutUtils.CanBeCutWithVoid)).Register(() => InstanceVoidCutUtils.CanBeCutWithVoid(_element));
        configuration.Extension(nameof(InstanceVoidCutUtils.GetCuttingVoidInstances)).Register(() => InstanceVoidCutUtils.GetCuttingVoidInstances(_element));
        configuration.Extension(nameof(PartUtils.GetAssociatedParts)).Register(() => PartUtils.GetAssociatedParts(_element.Document, _element.Id, includePartsWithAssociatedParts: true, includeAllChildren: true));
        configuration.Extension(nameof(PartUtils.HasAssociatedParts)).Register(() => PartUtils.HasAssociatedParts(_element.Document, _element.Id));
        configuration.Extension("CanBeMirrored").Register(() => ElementTransformUtils.CanMirrorElement(_element.Document, _element.Id));
        configuration.Extension("CanBeDeleted").Register(() => DocumentValidation.CanDeleteElement(_element.Document, _element.Id));

        configuration.Extension(nameof(InstanceVoidCutUtils.AddInstanceVoidCut)).NotSupported();
        configuration.Extension(nameof(InstanceVoidCutUtils.InstanceVoidCutExists)).NotSupported();
        configuration.Extension(nameof(InstanceVoidCutUtils.RemoveInstanceVoidCut)).NotSupported();
        configuration.Extension(nameof(ParameterFilterUtilities.IsParameterApplicable)).NotSupported();
        configuration.Extension(nameof(SolidSolidCutUtils.AddCutBetweenSolids)).NotSupported();
        configuration.Extension(nameof(SolidSolidCutUtils.RemoveCutBetweenSolids)).NotSupported();
        configuration.Extension(nameof(SolidSolidCutUtils.CanElementCutElement)).NotSupported();
        configuration.Extension(nameof(SolidSolidCutUtils.CutExistsBetweenElements)).NotSupported();
        configuration.Extension(nameof(SolidSolidCutUtils.SplitFacesOfCuttingSolid)).NotSupported();
        configuration.Extension(nameof(JoinGeometryUtils.AreElementsJoined)).NotSupported();
        configuration.Extension(nameof(JoinGeometryUtils.IsCuttingElementInJoin)).NotSupported();
        configuration.Extension(nameof(JoinGeometryUtils.JoinGeometry)).NotSupported();
        configuration.Extension(nameof(JoinGeometryUtils.SwitchJoinOrder)).NotSupported();
        configuration.Extension(nameof(JoinGeometryUtils.UnjoinGeometry)).NotSupported();
        configuration.Extension("Copy").Map(nameof(ElementTransformUtils.CopyElement)).NotSupported();
        configuration.Extension("Mirror").Map(nameof(ElementTransformUtils.MirrorElement)).NotSupported();
        configuration.Extension("Move").Map(nameof(ElementTransformUtils.MoveElement)).NotSupported();
        configuration.Extension("Rotate").Map(nameof(ElementTransformUtils.RotateElement)).NotSupported();

        var isDetailElement = RegisterCondition(configuration, nameof(DetailElementOrderUtils.IsDetailElement), () => DetailElementOrderUtils.IsDetailElement(_element.Document, _element.Document.ActiveView, _element.Id));
        if (isDetailElement)
        {
            configuration.Extension(nameof(DetailElementOrderUtils.BringForward)).NotSupported();
            configuration.Extension(nameof(DetailElementOrderUtils.BringToFront)).NotSupported();
            configuration.Extension(nameof(DetailElementOrderUtils.SendBackward)).NotSupported();
            configuration.Extension(nameof(DetailElementOrderUtils.SendToBack)).NotSupported();
        }

#if REVIT2024_OR_GREATER
        var isBendingDetail = RegisterCondition(configuration, nameof(RebarBendingDetail.IsBendingDetail), () => RebarBendingDetail.IsBendingDetail(_element));
        if (isBendingDetail)
        {
            configuration.Extension("GetBendingDetailHost").Register(() => RebarBendingDetail.GetHost(_element));
            configuration.Extension("GetBendingDetailPosition").Register(() => RebarBendingDetail.GetPosition(_element));
            configuration.Extension("GetBendingDetailRotation").Register(() => RebarBendingDetail.GetRotation(_element));
#if REVIT2025_OR_GREATER
            configuration.Extension(nameof(RebarBendingDetail.IsRealisticBendingDetail)).Register(() => RebarBendingDetail.IsRealisticBendingDetail(_element));
            configuration.Extension(nameof(RebarBendingDetail.IsSchematicBendingDetail)).Register(() => RebarBendingDetail.IsSchematicBendingDetail(_element));
            configuration.Extension("GetBendingDetailHosts").Register(() => RebarBendingDetail.GetHosts(_element));
            configuration.Extension("GetBendingDetailTagRelativePosition").Register(() => RebarBendingDetail.GetTagRelativePosition(_element));
            configuration.Extension("GetBendingDetailTagRelativeRotation").Register(() => RebarBendingDetail.GetTagRelativeRotation(_element));
#endif
        }
#endif
#if REVIT2025_OR_GREATER

        var isMultiAlignSupported = RegisterCondition(configuration, "IsMultiAlignSupported", () => AnnotationMultipleAlignmentUtils.ElementSupportsMultiAlign(_element));
        if (isMultiAlignSupported)
        {
            configuration.Extension(nameof(AnnotationMultipleAlignmentUtils.GetAnnotationOutlineWithoutLeaders)).Register(() => AnnotationMultipleAlignmentUtils.GetAnnotationOutlineWithoutLeaders(_element));
            configuration.Extension(nameof(AnnotationMultipleAlignmentUtils.MoveWithAnchoredLeaders)).NotSupported();
        }
#endif
#if REVIT2026_OR_GREATER

        if (CoordinationModels.IsSupported)
        {
            ConfigureCoordinationModelExtensions(configuration);
        }
#endif
    }
#if REVIT2026_OR_GREATER

    private void ConfigureCoordinationModelExtensions(IMemberConfigurator configuration)
    {
        var isCoordinationModelInstance = RegisterCondition(configuration, nameof(CoordinationModelLinkUtils.IsCoordinationModelInstance), () => CoordinationModelLinkUtils.IsCoordinationModelInstance(_element.Document, _element));
        if (isCoordinationModelInstance)
        {
            configuration.Extension(nameof(CoordinationModelLinkUtils.GetAllPropertiesForReferenceInsideCoordinationModel)).NotSupported();
            configuration.Extension(nameof(CoordinationModelLinkUtils.GetCategoryForReferenceInsideCoordinationModel)).NotSupported();
            configuration.Extension(nameof(CoordinationModelLinkUtils.GetVisibilityOverrideForReferenceInsideCoordinationModel)).NotSupported();
            configuration.Extension(nameof(CoordinationModelLinkUtils.SetVisibilityOverrideForReferenceInsideCoordinationModel)).NotSupported();
            configuration.Extension("GetCoordinationModelVisibilityOverride").Map(nameof(CoordinationModelLinkUtils.GetVisibilityOverride)).NotSupported();
            configuration.Extension("SetCoordinationModelVisibilityOverride").Map(nameof(CoordinationModelLinkUtils.SetVisibilityOverride)).NotSupported();
        }
    }
#endif
}
