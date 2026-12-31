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


namespace Autodesk.Revit.DB;

/// <summary>An object of the Revit API that Revit owns.</summary>
public abstract class APIObject : IDisposable
{
    public void Dispose() { }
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
