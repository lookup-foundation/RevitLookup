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
using RevitLookup.Playground.Revit.Model.Units;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>A view of the model.</summary>
public abstract class View : Element
{
    private protected View(SampleElement record) : base(record)
    {
    }

    public string Title
    {
        get
        {
            m_proxy.Document.Session.EnsureReadable(m_proxy);

            return m_proxy.Title;
        }
    }

    public ViewType ViewType => this switch { ViewPlan => ViewType.FloorPlan, ViewSchedule => ViewType.Schedule, _ => ViewType.DrawingSheet };
    public int Scale { get => m_proxy.Get(this is ViewPlan ? ViewValues.GetScale(m_proxy) : 1); set => m_proxy.Set(value); }
    public ViewDetailLevel DetailLevel { get => m_proxy.Get(ViewValues.GetDetailLevel(m_proxy)); set => m_proxy.Set(value); }
    public ViewDiscipline Discipline { get => m_proxy.Get(m_proxy.CreateRandom("Discipline").WeightedRandom([ViewDiscipline.Architectural, ViewDiscipline.Coordination, ViewDiscipline.Mechanical], [0.7f, 0.2f, 0.1f])); set => m_proxy.Set(value); }
    public ElementId ViewTemplateId { get => m_proxy.Get(ViewValues.FindTemplate(m_proxy).ObjectId); set => m_proxy.Set(value); }
    public Level? GenLevel => ViewValues.FindLevel(m_proxy)?.Object as Level;
    public SketchPlane? SketchPlane => GenLevel is { } level ? new SketchPlane(level.m_proxy) : null;
    public SunAndShadowSettings? SunAndShadowSettings => this is ViewPlan ? (SunAndShadowSettings)ProjectElement.GetSunSettings(m_proxy.Document).Object : null;
    public BoundingBoxXYZ? CropBox => this is ViewPlan ? new BoundingBoxXYZ(ViewValues.CreateCropBox(m_proxy)) : null;
    public bool CropBoxActive { get => m_proxy.Get(this is ViewPlan && m_proxy.CreateRandom("CropBoxActive").Bool(0.4f)); set => m_proxy.Set(value); }
    public BoundingBoxUV Outline => new(ViewValues.GetPaperSize(m_proxy).Width, ViewValues.GetPaperSize(m_proxy).Height);
    public bool IsTemplate => false;
    public virtual XYZ Origin => new(0, 0, ViewValues.GetElevation(m_proxy));
    public XYZ ViewDirection => XYZ.BasisZ;
    public ICollection<ElementId> GetFilters() => [.. ViewValues.FindFilters(m_proxy).Select(static filter => filter.ObjectId)];
}

/// <summary>A plan of a storey.</summary>
public class ViewPlan : View
{
    internal ViewPlan(SampleElement record) : base(record)
    {
    }

    public PlanViewRange GetViewRange() => new(m_proxy);
    public ElementId GetUnderlayBaseLevel() => ViewValues.FindUnderlay(m_proxy).ObjectId;
}

/// <summary>The planes of a plan.</summary>
public class PlanViewRange : IDisposable
{
    internal readonly SampleElement m_proxy;

    internal PlanViewRange(SampleElement plan)
    {
        m_proxy = plan;
    }

    public static ElementId Current => new(-4);
    public void Dispose() { }
}

/// <summary>The plane on which a person draws.</summary>
public class SketchPlane : Element
{
    internal SketchPlane(SampleElement record) : base(record)
    {
    }
}

/// <summary>The position of the sun in a view.</summary>
public class SunAndShadowSettings : Element
{
    internal SunAndShadowSettings(SampleElement record) : base(record)
    {
    }

    public double Altitude => Math.Round(double.DegreesToRadians(35), 9);
    public DateTime ActiveFrameTime => new(2026, 6, 21, 15, 0, 0, DateTimeKind.Utc);
}

/// <summary>A schedule.</summary>
public class ViewSchedule : View
{
    internal ViewSchedule(SampleElement record) : base(record)
    {
    }

    public string KeyScheduleParameterName => throw new InvalidOperationException("The schedule is not a key schedule.");
    public double RowHeight => SampleQuantity.FromMillimeters(m_proxy.CreateRandom("RowHeight").Int(4, 8)).InternalValue;
    public ElementId BodyTextTypeId { get => m_proxy.Get(ProjectElement.GetTextType(m_proxy.Document, 2).ObjectId); set => m_proxy.Set(value); }
    public bool HasStripedRows { get => m_proxy.Get(m_proxy.CreateRandom("HasStripedRows").Bool(0.35f)); set => m_proxy.Set(value); }
    public int GetSegmentCount() => ViewValues.GetSegmentCount(m_proxy);
}

/// <summary>A sheet with views.</summary>
public class ViewSheet : View
{
    internal ViewSheet(SampleElement record) : base(record)
    {
    }

    public string SheetNumber { get => m_proxy.Get(SheetLayout.GetNumber(m_proxy.Index)); set => m_proxy.Set(value); }
    public bool IsPlaceholder => false;
    public ISet<ElementId> GetAllPlacedViews() => SheetLayout.GetViews(m_proxy).Select(static view => view.ObjectId).ToHashSet();
    public ICollection<ElementId> GetAllViewports() => [.. SheetLayout.GetViewports(m_proxy).Select(static viewport => viewport.ObjectId)];
    public IList<ElementId> GetAllRevisionIds() => [.. ViewValues.GetRevisions(m_proxy).Select(static revision => revision.ObjectId)];
    public ElementId GetCurrentRevision() => ViewValues.GetRevisions(m_proxy).LastOrDefault().ObjectId;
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
    public ElementId SheetId => m_proxy.Place!.Sheet.ObjectId;
    public Outline GetBoxOutline() => m_proxy.Place!.CreateOutline();
}
