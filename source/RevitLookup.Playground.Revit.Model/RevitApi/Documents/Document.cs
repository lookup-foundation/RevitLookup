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

using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>An open project.</summary>
public partial class Document
{
    internal readonly SampleDocument m_proxy;

    internal Document(SampleDocument document)
    {
        m_proxy = document;
    }

    public string Title => Path.GetFileNameWithoutExtension(m_proxy.Name);
    public string PathName => Path.HasExtension(m_proxy.Name) ? $@"C:\Projects\{m_proxy.Name}" : string.Empty;
    public View ActiveView => (View)m_proxy.ActiveView.Object;
    public bool IsReadOnly => false;
    public bool IsLinked => m_proxy.Link is not null;
    public bool IsModifiable => m_proxy.OpenTransaction is not null;
    public bool IsValidObject => m_proxy.IsValid;

    public Element GetElement(ElementId? id)
    {
        return id is null ? null! : m_proxy.FindElement(id.Value)?.Object!;
    }

    public Element? GetElement(string uniqueId)
    {
        return m_proxy.FindElement(uniqueId)?.Object;
    }

    public Units GetUnits()
    {
        return new Units();
    }

    public ICollection<ElementId> Delete(ElementId elementId)
    {
        return Delete([elementId]);
    }

    public ICollection<ElementId> Delete(ICollection<ElementId> elementIds)
    {
        return [.. m_proxy.Delete([.. elementIds.Select(id => m_proxy.FindElement(id.Value) ?? throw new Exceptions.ArgumentException("The element does not exist in the document."))]).Select(static element => element.ObjectId)];
    }

    public bool Close(bool saveModified)
    {
        throw new InvalidOperationException("Close is not allowed when API is active.");
    }
}
