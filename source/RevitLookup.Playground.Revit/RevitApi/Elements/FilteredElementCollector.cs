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
using RevitLookup.Playground.Revit.Model.Elements.Members;

namespace Autodesk.Revit.DB;

/// <summary>A condition for the elements of a document.</summary>
public abstract class ElementFilter : IDisposable
{
    public bool PassesFilter(Element element) => Passes(element.m_proxy);
    internal abstract bool Passes(SampleElement element);
    public void Dispose() { }
}

/// <summary>Selects the elements that belong to one view.</summary>
public sealed class ElementOwnerViewFilter : ElementFilter
{
    public ElementOwnerViewFilter(ElementId viewId)
    {
    }

    internal override bool Passes(SampleElement element) => false;
}

/// <summary>Selects the types of the elements.</summary>
public sealed class ElementIsElementTypeFilter(bool inverted) : ElementFilter
{
    public ElementIsElementTypeFilter() : this(inverted: false)
    {
    }

    internal override bool Passes(SampleElement element) => element is SampleElementType != inverted;
}

/// <summary>Selects the elements of a class.</summary>
public sealed class ElementClassFilter(Type type) : ElementFilter
{
    internal override bool Passes(SampleElement element) => type.IsInstanceOfType(element.Object);
}

/// <summary>Selects the elements that pass one of the filters.</summary>
public sealed class LogicalOrFilter(IList<ElementFilter> filters) : ElementFilter
{
    public LogicalOrFilter(ElementFilter filter1, ElementFilter filter2) : this([filter1, filter2])
    {
    }

    internal override bool Passes(SampleElement element) => filters.Any(filter => filter.Passes(element));
}

/// <summary>Finds the elements of a document.</summary>
public sealed class FilteredElementCollector : IEnumerable<Element>, IDisposable
{
    internal IEnumerable<SampleElement> m_proxy;

    public FilteredElementCollector(Document document)
    {
        m_proxy = [.. document.m_proxy.Elements, .. document.m_proxy.ElementTypes, ProjectElement.GetInformation(document.m_proxy)];
    }

    public FilteredElementCollector(Document document, ElementId viewId)
    {
        var level = document.m_proxy.FindElement(viewId.Value) is { } view ? ViewValues.FindLevel(view) : null;
        m_proxy = level is null ? [] : document.m_proxy.Elements.Where(element => element.Level?.Name == level.Name);
    }

    public static bool IsViewValidForElementIteration(Document document, ElementId viewId) => document.m_proxy.FindElement(viewId.Value)?.Category.Identifier is BuiltInCategory.OST_Views;

    public FilteredElementCollector WhereElementIsNotElementType() => Select(static element => element is not SampleElementType);
    public FilteredElementCollector WhereElementIsElementType() => Select(static element => element is SampleElementType);
    public FilteredElementCollector OfCategory(BuiltInCategory category) => Select(element => element.Category.Identifier == category);
    public FilteredElementCollector OfCategoryId(ElementId categoryId) => OfCategory((BuiltInCategory)categoryId.Value);
    public FilteredElementCollector OfClass(Type type) => Select(element => type.IsInstanceOfType(element.Object));
    public FilteredElementCollector WherePasses(ElementFilter filter) => Select(filter.Passes);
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
