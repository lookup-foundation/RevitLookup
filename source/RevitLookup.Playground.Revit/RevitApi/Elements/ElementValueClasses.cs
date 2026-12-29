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

using System.Globalization;

namespace Autodesk.Revit.DB;

/// <summary>An object of the Revit API that Revit owns.</summary>
public abstract class APIObject : IDisposable
{
    public virtual bool IsReadOnly => false;
    public void Dispose() { }
}

/// <summary>The type of a change of an element that starts an updater.</summary>
public sealed class ChangeType
{
    internal readonly ElementId m_proxy;

    internal ChangeType(ElementId parameterId)
    {
        m_proxy = parameterId;
    }

    public override string ToString() => $"Parameter {m_proxy}";
}

/// <summary>The identifier of a workset.</summary>
public sealed class WorksetId
{
    internal readonly int m_proxy;

    public WorksetId(int id)
    {
        m_proxy = id;
    }

    public int IntegerValue => m_proxy;
    public override string ToString() => m_proxy.ToString(CultureInfo.InvariantCulture);
}

/// <summary>A part of an element without its own identifier.</summary>
public class Subelement
{
    internal readonly Element m_proxy;

    internal Subelement(Element element)
    {
        m_proxy = element;
    }

    public Document Document => m_proxy.Document;
    public Element Element => m_proxy;
    public string UniqueId => m_proxy.UniqueId;
    public Reference GetReference() => new(m_proxy);
}

/// <summary>A reference of an element to a file.</summary>
public sealed class ExternalFileReference;
