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

using Autodesk.Revit.DB.Architecture;

namespace RevitLookup.Playground.Revit.Descriptors;

/// <summary>
///     Describes the elements, their types, and their parameters.
/// </summary>
internal static class ElementDescriptors
{
    /// <summary>
    ///     Gets the map of the classes.
    /// </summary>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        .Add<Element>(static element => Describe(element, members =>
        {
            members.Member(nameof(Element.GetDependentElements)).Resolve(() => element.GetDependentElements(null));
            members.Member(nameof(Element.GetMaterialArea)).Resolve(() => SampleVariants.Create([.. element.GetMaterialIds(returnPaintMaterials: false)], materialId => element.Document.GetElement(materialId)!.Name, materialId => element.GetMaterialArea(materialId, usePaintMaterial: false)));
            members.Member("Geometry").Resolve(() => Variants.Values<GeometryElement>(2)
                .Add(() => element[new Options()], "Active view")
                .Add(() => element[new Options { DetailLevel = ViewDetailLevel.Fine }], "Model, Fine detail level"));
            members.Extension("BoundingBox").Register(() => Variants.Values<BoundingBoxXYZ>(2)
                .Add(() => element.get_BoundingBox(null), "Model")
                .Add(() => element.get_BoundingBox(element.Document.ActiveView), "Active view"));
            members.Extension("Rotate").Map("RotateElement").NotSupported();
        }))
        .Add<HostObject>(static hostObject => Describe(hostObject, members =>
        {
            members.Member(nameof(HostObject.FindInserts)).Resolve(() => hostObject.FindInserts(addRectOpenings: true, includeShadows: true, includeEmbeddedWalls: true, includeSharedEmbeddedInserts: true));
            members.Extension(nameof(HostObjectUtils.GetTopFaces)).Register(() => HostObjectUtils.GetTopFaces(hostObject));
        }, () => FindStructure(hostObject)))
        .Add<Wall>(static wall => Describe(wall, members => members.Extension("IsJoinAllowedAtEnd").Register(() => SampleVariants.CreateForEnds(end => WallUtils.IsWallJoinAllowedAtEnd(wall, end))), () => FindStructure(wall)))
        .Add<HostObjAttributes>(static hostType => Describe(hostType, findPreview: hostType.GetCompoundStructure))
        .Add<CompoundStructure>(static structure => new SampleDescriptor { FindPreview = () => structure })
        .Add<CompoundStructureLayer>(static layer => new SampleDescriptor($"{layer.Function}"))
        .Add<SpatialElement>(static spatialElement => Describe(spatialElement, findPreview: () => spatialElement.Area > 0 ? spatialElement : null))
        .Add<BoundarySegment>(static segment => new SampleDescriptor($"ID{segment.ElementId}") { Quantity = (segment.GetCurve().Length, SpecTypeId.Length) })
        .Add<Material>(static material => Describe(material, findPreview: () => material.Color))
        .Add<ViewSheet>(static sheet => Describe(sheet, findPreview: () => sheet.IsPlaceholder ? null : sheet))
        .Add<ElementId>(static elementId => new ElementIdDescriptor(elementId))
        .Add<Category>(static category => new SampleDescriptor(category.Name))
        .Add<Parameter>(static parameter => new SampleDescriptor(parameter.Definition.Name, parameter.IsShared ? $"{parameter.GUID}" : $"{((InternalDefinition)parameter.Definition).BuiltInParameter}"))
        .Add<Definition>(static definition => new SampleDescriptor(definition.Name))
        .Build();

    private static SampleDescriptor Describe(Element element, Action<IMemberConfigurator>? configureMembers = null, Func<object?>? findPreview = null)
    {
        var name = element is View view ? view.Title : element.Name;

        return new SampleDescriptor(name.Length == 0 ? $"ID{element.Id}" : $"{name}, ID{element.Id}", $"{element.Id}")
        {
            RowText = element.m_proxy.Mark is { Length: > 0 } mark ? mark : $"{element.Id}",
            ReadSummary = () => ReadSummary(element),
            FindPreview = () => findPreview?.Invoke() ?? element.get_BoundingBox(null),
            ConfigureMembers = configureMembers
        };
    }

    private static CompoundStructure? FindStructure(HostObject hostObject)
    {
        return (hostObject.Document.GetElement(hostObject.GetTypeId()) as HostObjAttributes)?.GetCompoundStructure();
    }

    /// <summary>
    ///     Throws the exception of an unreadable element after the window opens it. The tree shows the element.
    /// </summary>
    private static string? ReadSummary(Element element)
    {
        element.m_proxy.Document.Session.EnsureReadable(element.m_proxy);

        return null;
    }
}
