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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;

namespace Autodesk.Revit.DB;

/// <summary>A category of the elements of a document.</summary>
public class Category : APIObject
{
    internal readonly (SampleDocument Document, SampleCategory Category) m_proxy;

    internal Category(SampleDocument document, SampleCategory category)
    {
        m_proxy = (document, category);
    }

    public string Name => m_proxy.Category.Name;
    public ElementId Id => new(BuiltInCategory);
    public BuiltInCategory BuiltInCategory => m_proxy.Category.Identifier;
    public CategoryType CategoryType => m_proxy.Category.Name is "Grids" or "Levels" ? CategoryType.Annotation : CategoryType.Model;
    public Color? LineColor => CategoryValues.GetLineColor(m_proxy.Category);
    public Material? Material => CategoryValues.FindMaterial(m_proxy.Document, m_proxy.Category)?.Object as Material;
    public Category? Parent => null;
    public bool HasMaterialQuantities => m_proxy.Category.HasLevel && m_proxy.Category.Name is not ("Rooms" or "Parking");
    public static Category? GetCategory(Document document, BuiltInCategory categoryId) => document.m_proxy.FindCategory(categoryId);
    public static Category? GetCategory(Document document, ElementId? categoryId) => categoryId is null ? null : GetCategory(document, (BuiltInCategory)categoryId.Value);
    public static bool IsBuiltInCategory(ForgeTypeId categoryTypeId) => categoryTypeId.TypeId.StartsWith("autodesk.revit.category", StringComparison.Ordinal);
}
