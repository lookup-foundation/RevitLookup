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

using Autodesk.Revit.DB.ExtensibleStorage;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Elements;

/// <summary>
///     Describes an element.
/// </summary>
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
    public string RowText => _element.m_proxy.Mark is { Length: > 0 } mark ? mark : _element.Id.ToString();

    /// <inheritdoc />
    /// <exception cref="Autodesk.Revit.Exceptions.InternalException">A person selected the failure of the reading.</exception>
    /// <remarks>Only the description of an open object contains the summary, so the tree shows the element.</remarks>
    public string? Summary
    {
        get
        {
            _element.m_proxy.Document.Session.EnsureReadable(_element.m_proxy);

            return null;
        }
    }

    /// <summary>
    ///     Returns the name of an element without its ID.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The title of a view with its type, for example <c>Floor Plan: Level 1</c>, or the name of another element.</returns>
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

    /// <inheritdoc />
    public virtual PreviewSource? GetPreviewSource()
    {
        return _element.m_proxy.Geometry is { } geometry ? new DimensionsSource(new BoundingBoxXYZ(geometry.Box)) : null;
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
        configuration.Member(nameof(Element.GetEntity)).Resolve(ResolveGetEntity);
        configuration.Member(nameof(Element.GetPhaseStatus)).Resolve(() => Variants.ForPhases(_element.Document, _element.GetPhaseStatus));
        configuration.Member("Geometry").Resolve(ResolveGeometry);
        // C# declares only one indexed property with a name in a class
        configuration.Extension("BoundingBox").Register(ResolveBoundingBox);
        configuration.Extension(nameof(JoinGeometryUtils.GetJoinedElements)).Register(() => JoinGeometryUtils.GetJoinedElements(_element.Document, _element));
        configuration.Extension(nameof(WorksharingUtils.GetCheckoutStatus)).Register(() => WorksharingUtils.GetCheckoutStatus(_element.Document, _element.Id));
        configuration.Extension("CanBeDeleted").Register(() => DocumentValidation.CanDeleteElement(_element.Document, _element.Id));
        configuration.Extension("Rotate").Map("RotateElement").NotSupported();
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

        string GetMaterialName(ElementId materialId)
        {
            return _element.Document.GetElement(materialId)?.Name ?? $"ID{materialId}";
        }

        IVariant ResolveGetEntity()
        {
            return Variants.ForEach([.. Schema.ListSchemas().Where(schema => _element.GetEntitySchemaGuids().Contains(schema.GUID))], static schema => schema.SchemaName, _element.GetEntity);
        }

        IVariant ResolveBoundingBox()
        {
            return Variants.Values<BoundingBoxXYZ>(2)
                .Add(() => _element.get_BoundingBox(null), "Model")
                .Add(() => _element.get_BoundingBox(_element.Document.ActiveView), "Active view");
        }

        IVariant ResolveGeometry()
        {
            var detailLevels = Enum.GetValues<ViewDetailLevel>();
            var variants = Variants.Values<GeometryElement>((detailLevels.Length + 1) * 2);

            foreach (var ending in new[] { "", ", including non-visible objects" })
            {
                variants.Add(() => _element[new Options()], $"Active view{ending}");
            }

            foreach (var ending in new[] { "", ", including non-visible objects" })
            {
                foreach (var detailLevel in detailLevels)
                {
                    variants.Add(() => _element[new Options { DetailLevel = detailLevel }], $"Model, {detailLevel} detail level{ending}");
                }
            }

            return variants;
        }
    }
}
