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
using RevitLookup.Playground.Revit.Model.Views;

namespace Autodesk.Revit.DB;

/// <summary>A view of the model.</summary>
public abstract class View : Element
{
    private protected View(SampleElement element) : base(element)
    {
    }

    public string Title => m_proxy.Title;
    public virtual XYZ Origin => new(0, 0, ViewValues.GetElevation(m_proxy));
}

/// <summary>A plan of a storey.</summary>
public class ViewPlan : View
{
    internal ViewPlan(SampleElement element) : base(element)
    {
    }
}

/// <summary>A schedule.</summary>
public class ViewSchedule : View
{
    internal ViewSchedule(SampleElement element) : base(element)
    {
    }
}

/// <summary>A sheet with views.</summary>
public class ViewSheet : View
{
    internal ViewSheet(SampleElement element) : base(element)
    {
    }

    public ICollection<ElementId> GetAllViewports()
    {
        return [.. SheetLayout.GetViewports(m_proxy).Select(static viewport => viewport.ObjectId)];
    }
}

/// <summary>A view on a sheet.</summary>
public class Viewport : Element
{
    internal new readonly ProjectElement m_proxy;

    internal Viewport(ProjectElement element) : base(element)
    {
        m_proxy = element;
    }

    public ElementId ViewId => m_proxy.Placement!.View.ObjectId;
}
