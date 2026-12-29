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
using Autodesk.Revit.ApplicationServices;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>An open project.</summary>
public partial class Document : IDisposable
{
    internal readonly SampleDocument m_proxy;

    internal Document(SampleDocument record)
    {
        m_proxy = record;
    }

    public string Title => Path.GetFileNameWithoutExtension(m_proxy.Name);
    public string PathName => Path.HasExtension(m_proxy.Name) ? $@"C:\Projects\{m_proxy.Name}" : "";
    public Guid CreationGUID => Guid.Parse(StableHash.CreateGuid(m_proxy.Name));
    public Application Application => m_proxy.Session.Application;
    public View ActiveView => (View)m_proxy.ActiveView.Object;
    public ProjectInfo ProjectInformation => (ProjectInfo)ProjectElement.GetInformation(m_proxy).Object;
    public Settings Settings => new(m_proxy);
    public PhaseArray Phases => new([.. ProjectElement.PhaseNames.Select((_, index) => (Phase)ProjectElement.GetPhase(m_proxy, index).Object)]);
    public Family? OwnerFamily => null;
    public FamilyManager FamilyManager => throw new InvalidOperationException("The document is not a family document.");
    public DisplayUnit DisplayUnitSystem => m_proxy.Units.DisplayUnitSystem;
    public bool IsFamilyDocument => false;
    public bool IsReadOnly => false;
    public bool IsLinked => m_proxy.Link is not null;
    public bool IsModifiable => m_proxy.OpenTransaction is not null;
    public bool IsValidObject => m_proxy.IsValid;
    public Element GetElement(ElementId? id) => id is null ? null! : m_proxy.FindElement(id.Value)?.Object!;
    public Element? GetElement(string uniqueId) => m_proxy.FindElement(uniqueId)?.Object;
    public Element GetElement(Reference reference) => GetElement(reference.ElementId);
    public Subelement? GetSubelement(Reference reference) => GetElement(reference) is { } element ? new Subelement(element) : null;
    public ElementId GetDefaultFamilyTypeId(ElementId familyCategoryId) => m_proxy.GetElementTypes(m_proxy.FindCategory((BuiltInCategory)familyCategoryId.Value)?.Name ?? "").FirstOrDefault().ObjectId;
    public Units GetUnits() => new(m_proxy.Units);
    public IList<FailureMessage> GetWarnings() => DocumentWarnings.Create(m_proxy);
    public ICollection<ElementId> Delete(ElementId elementId) => Delete([elementId]);
    public ICollection<ElementId> Delete(ICollection<ElementId> elementIds) => [.. m_proxy.Delete([.. elementIds.Select(id => m_proxy.FindElement(id.Value) ?? throw new Exceptions.ArgumentException("The element does not exist in the document."))]).Select(static element => element.ObjectId)];
    public void Regenerate() { }
    public bool Close(bool saveModified) => throw new InvalidOperationException("Close is not allowed when API is active.");
    public void Dispose() { }
}

/// <summary>The settings of a project.</summary>
public class Settings : APIObject
{
    internal readonly SampleDocument m_proxy;

    internal Settings(SampleDocument document)
    {
        m_proxy = document;
    }

    public Categories Categories => new(m_proxy);
}

/// <summary>The categories of a project.</summary>
public class Categories : APIObject, IEnumerable
{
    internal readonly SampleDocument m_proxy;

    internal Categories(SampleDocument document)
    {
        m_proxy = document;
    }

    public int Size => SampleCategory.All.Count;
    public bool IsEmpty => Size == 0;
    public IEnumerator GetEnumerator() => SampleCategory.All.Select(category => new Category(m_proxy, category)).GetEnumerator();
}

/// <summary>The parameters and the types of a family document.</summary>
public class FamilyManager
{
    public FamilyParameter? GetAssociatedFamilyParameter(Parameter elementParameter) => null;
}

/// <summary>A parameter of a family document.</summary>
public class FamilyParameter;

/// <summary>The phases of a project.</summary>
public class PhaseArray(Phase[] phases) : APIObject, IEnumerable
{
    internal readonly Phase[] m_proxy = phases;
    public int Size => m_proxy.Length;
    public bool IsEmpty => Size == 0;
    public IEnumerator GetEnumerator() => m_proxy.GetEnumerator();
}

/// <summary>The path of a model.</summary>
public abstract class ModelPath : IDisposable
{
    internal readonly string m_proxy;

    private protected ModelPath(string path)
    {
        m_proxy = path;
    }

    public bool Empty => m_proxy.Length == 0;
    public bool ServerPath => false;
    public void Dispose() { }
}

/// <summary>The path of a file on a disk.</summary>
public class FilePath : ModelPath
{
    public FilePath(string path) : base(path)
    {
    }
}

/// <summary>The conversion of the paths of the models.</summary>
public static class ModelPathUtils
{
    public static string ConvertModelPathToUserVisiblePath(ModelPath path) => path.m_proxy;
    public static ModelPath ConvertUserVisiblePathToModelPath(string strPath) => new FilePath(strPath);
}
