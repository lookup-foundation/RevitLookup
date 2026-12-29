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
using RevitLookup.Playground.Revit.Model.Elements;

namespace Autodesk.Revit.DB;

/// <summary>A condition for the elements of a document.</summary>
public abstract class ElementFilter : IDisposable
{
    public bool PassesFilter(Element element) => Passes(element);
    private protected abstract bool Passes(Element element);
    public void Dispose() { }
}

/// <summary>Selects the elements that belong to one view.</summary>
public sealed class ElementOwnerViewFilter : ElementFilter
{
    public ElementOwnerViewFilter(ElementId viewId)
    {
    }

    private protected override bool Passes(Element element) => false;
}

/// <summary>Finds the elements of a document.</summary>
public sealed class FilteredElementCollector : IEnumerable<Element>, IDisposable
{
    internal IEnumerable<SampleElement> m_proxy;

    public FilteredElementCollector(Document document)
    {
        m_proxy = document.m_proxy.Elements.Concat(document.m_proxy.ElementTypes);
    }

    public FilteredElementCollector WhereElementIsNotElementType() => Select(static element => element is not SampleElementType);
    public FilteredElementCollector WhereElementIsElementType() => Select(static element => element is SampleElementType);
    public FilteredElementCollector OfCategory(BuiltInCategory category) => Select(element => element.Category.Identifier == category);
    public FilteredElementCollector OfCategoryId(ElementId categoryId) => OfCategory((BuiltInCategory)categoryId.Value);
    public FilteredElementCollector OfClass(Type type) => Select(element => type.IsInstanceOfType(element.Object));
    public FilteredElementCollector WherePasses(ElementFilter filter) => Select(element => filter.PassesFilter(element.Object));
    public Element? FirstElement() => this.FirstOrDefault();
    public IList<Element> ToElements() => [.. this];
    public ICollection<ElementId> ToElementIds() => [.. m_proxy.Select(static element => element.ObjectId)];
    public int GetElementCount() => m_proxy.Count();
    public IEnumerator<Element> GetEnumerator() => m_proxy.Select(static element => element.Object).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Dispose() { }

    private FilteredElementCollector Select(Func<SampleElement, bool> filter)
    {
        m_proxy = m_proxy.Where(filter);
        return this;
    }
}
