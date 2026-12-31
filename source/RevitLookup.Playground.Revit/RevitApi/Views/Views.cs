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

/// <summary>A view of the model.</summary>
public abstract class View : Element
{
    private protected View(SampleElement record) : base(record)
    {
    }

    public string Title => m_proxy.Title;
    public BoundingBoxUV Outline => new(ViewValues.GetPaperSize(m_proxy).Width, ViewValues.GetPaperSize(m_proxy).Height);
    public virtual XYZ Origin => new(0, 0, ViewValues.GetElevation(m_proxy));
}

/// <summary>A plan of a storey.</summary>
public class ViewPlan : View
{
    internal ViewPlan(SampleElement record) : base(record)
    {
    }
}

/// <summary>A schedule.</summary>
public class ViewSchedule : View
{
    internal ViewSchedule(SampleElement record) : base(record)
    {
    }
}

/// <summary>A sheet with views.</summary>
public class ViewSheet : View
{
    internal ViewSheet(SampleElement record) : base(record)
    {
    }

    public bool IsPlaceholder => false;
    public ICollection<ElementId> GetAllViewports() => [.. SheetLayout.GetViewports(m_proxy).Select(static viewport => viewport.ObjectId)];
}

/// <summary>A view on a sheet.</summary>
public class Viewport : Element
{
    internal new readonly ProjectElement m_proxy;

    internal Viewport(ProjectElement record) : base(record)
    {
        m_proxy = record;
    }

    public ElementId ViewId => m_proxy.Place!.View.ObjectId;
    public Outline GetBoxOutline() => m_proxy.Place!.CreateOutline();
}
