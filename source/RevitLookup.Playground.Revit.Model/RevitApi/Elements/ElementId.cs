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

/// <summary>The identifier of an element, a category, or a parameter.</summary>
public class ElementId : IEquatable<ElementId>
{
    internal readonly long m_proxy;

    public ElementId(long id)
    {
        m_proxy = id;
    }

    public ElementId(BuiltInCategory category) : this((long)category)
    {
    }

    public ElementId(BuiltInParameter parameter) : this((long)parameter)
    {
    }

    public static ElementId InvalidElementId => new(-1);
    public long Value => m_proxy;

    public static bool operator ==(ElementId? first, ElementId? second)
    {
        return first?.Value == second?.Value;
    }

    public static bool operator !=(ElementId? first, ElementId? second)
    {
        return !(first == second);
    }

    public bool Equals(ElementId? other)
    {
        return this == other;
    }

    public override bool Equals(object? obj)
    {
        return obj is ElementId other && this == other;
    }

    public override int GetHashCode()
    {
        return Value.GetHashCode();
    }

    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
