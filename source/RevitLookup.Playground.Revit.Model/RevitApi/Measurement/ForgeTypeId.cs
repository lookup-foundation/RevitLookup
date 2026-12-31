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

/// <summary>The identifier of a unit, a symbol, a parameter, or a type of data.</summary>
public class ForgeTypeId : IEquatable<ForgeTypeId>
{
    internal readonly string m_proxy;

    public ForgeTypeId(string typeId)
    {
        m_proxy = typeId;
    }

    public string TypeId => m_proxy;

    public static bool operator ==(ForgeTypeId? lhs, ForgeTypeId? rhs)
    {
        return lhs?.TypeId == rhs?.TypeId;
    }

    public static bool operator !=(ForgeTypeId? lhs, ForgeTypeId? rhs)
    {
        return !(lhs == rhs);
    }

    public bool Empty()
    {
        return TypeId.Length == 0;
    }

    public bool Equals(ForgeTypeId? other)
    {
        return this == other;
    }

    public override bool Equals(object? obj)
    {
        return obj is ForgeTypeId other && this == other;
    }

    public override int GetHashCode()
    {
        return StringComparer.Ordinal.GetHashCode(TypeId);
    }
}

/// <summary>The types of the data of the parameters.</summary>
public static class SpecTypeId
{
    public static ForgeTypeId Length => new("autodesk.spec.aec:length-1.0.0");
    public static ForgeTypeId Area => new("autodesk.spec.aec:area-1.0.0");
    public static ForgeTypeId Volume => new("autodesk.spec.aec:volume-1.0.0");
    public static ForgeTypeId Angle => new("autodesk.spec.aec:angle-1.0.0");

    /// <summary>The types of the flags.</summary>
    public static class Boolean
    {
        public static ForgeTypeId YesNo => new("autodesk.spec.aec:yesNo-1.0.0");
    }

    /// <summary>The types of the integers.</summary>
    public static class Int
    {
        public static ForgeTypeId Integer => new("autodesk.spec.aec:integer-1.0.0");
    }

    /// <summary>The types of the texts.</summary>
    public static class String
    {
        public static ForgeTypeId Text => new("autodesk.spec.aec:text-1.0.0");
    }
}
