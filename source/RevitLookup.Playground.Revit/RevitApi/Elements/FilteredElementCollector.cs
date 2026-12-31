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

/// <summary>A condition for the elements of a <see cref="FilteredElementCollector" />.</summary>
public abstract class ElementFilter : IDisposable
{
    internal abstract bool Passes(SampleElement element);
    public void Dispose() { }
}

/// <summary>A condition for the owner view. No element of the sample has an owner view.</summary>
public sealed class ElementOwnerViewFilter : ElementFilter
{
    public ElementOwnerViewFilter(ElementId viewId)
    {
    }

    internal override bool Passes(SampleElement element) => false;
}

/// <summary>The search over the elements of a document.</summary>
public sealed class FilteredElementCollector(Document document) : IEnumerable<Element>, IDisposable
{
    internal IEnumerable<SampleElement> m_proxy = document.m_proxy.Elements;

    public FilteredElementCollector WhereElementIsNotElementType() => this;
    public FilteredElementCollector OfCategory(BuiltInCategory category) => Select(element => element.Category.Identifier == category);
    public FilteredElementCollector OfClass(Type type) => Select(element => type.IsInstanceOfType(element.Object));
    public FilteredElementCollector WherePasses(ElementFilter filter) => Select(filter.Passes);
    public Element? FirstElement() => this.FirstOrDefault();
    public IEnumerator<Element> GetEnumerator() => m_proxy.Select(static element => element.Object).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Dispose() { }

    private FilteredElementCollector Select(Func<SampleElement, bool> filter)
    {
        m_proxy = m_proxy.Where(filter);
        return this;
    }
}
