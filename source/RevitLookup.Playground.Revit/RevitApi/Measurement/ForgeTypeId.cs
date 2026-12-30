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
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace Autodesk.Revit.DB;

/// <summary>The identifier of a unit, a symbol, a parameter, or a type of data.</summary>
public class ForgeTypeId : IEquatable<ForgeTypeId>, IDisposable
{
    internal readonly string m_proxy;

    public ForgeTypeId(string typeId)
    {
        m_proxy = typeId;
    }

    public string TypeId => m_proxy;
    public static bool operator ==(ForgeTypeId? lhs, ForgeTypeId? rhs) => lhs?.TypeId == rhs?.TypeId;
    public static bool operator !=(ForgeTypeId? lhs, ForgeTypeId? rhs) => !(lhs == rhs);
    public bool Empty() => TypeId.Length == 0;
    public bool Equals(ForgeTypeId? other) => this == other;
    public override bool Equals(object? obj) => obj is ForgeTypeId other && this == other;
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(TypeId);
    public void Dispose() { }
}

/// <summary>The units of the sample model.</summary>
public static class UnitTypeId
{
    public static ForgeTypeId General => new("autodesk.unit.unit:general-1.0.0");
    public static ForgeTypeId Fixed => new("autodesk.unit.unit:fixed-1.0.0");
    public static ForgeTypeId Millimeters => new("autodesk.unit.unit:millimeters-1.0.0");
    public static ForgeTypeId SquareMeters => new("autodesk.unit.unit:squareMeters-1.0.0");
    public static ForgeTypeId CubicMeters => new("autodesk.unit.unit:cubicMeters-1.0.0");
    public static ForgeTypeId FeetFractionalInches => new("autodesk.unit.unit:feetFractionalInches-1.0.0");
    public static ForgeTypeId SquareFeet => new("autodesk.unit.unit:squareFeet-1.0.0");
    public static ForgeTypeId CubicFeet => new("autodesk.unit.unit:cubicFeet-1.0.0");
    public static ForgeTypeId Degrees => new("autodesk.unit.unit:degrees-1.0.0");
}

/// <summary>The symbols of the units.</summary>
public static class SymbolTypeId
{
    public static ForgeTypeId Mm => new("autodesk.unit.symbol:mm-1.0.0");
    public static ForgeTypeId MSup2 => new("autodesk.unit.symbol:mSup2-1.0.0");
    public static ForgeTypeId MSup3 => new("autodesk.unit.symbol:mSup3-1.0.0");
    public static ForgeTypeId Sf => new("autodesk.unit.symbol:sf-1.0.0");
    public static ForgeTypeId Cf => new("autodesk.unit.symbol:cf-1.0.0");
    public static ForgeTypeId Degree => new("autodesk.unit.symbol:degree-1.0.0");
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

/// <summary>The conversion of the internal units.</summary>
public static class UnitUtils
{
    public static double ConvertFromInternalUnits(double value, ForgeTypeId unitTypeId) => SampleUnit.Get(unitTypeId).FromInternal(value);
    public static double ConvertToInternalUnits(double value, ForgeTypeId unitTypeId) => SampleUnit.Get(unitTypeId).ToInternal(value);
    public static bool IsMeasurableSpec(ForgeTypeId specTypeId) => ProjectUnits.FindKind(specTypeId) is not null;
    public static IList<ForgeTypeId> GetAllMeasurableSpecs() => [.. Enum.GetValues<QuantityKind>().Select(ProjectUnits.GetSpec)];
    public static ForgeTypeId GetDiscipline(ForgeTypeId specTypeId) => IsMeasurableSpec(specTypeId) ? new ForgeTypeId("autodesk.spec.discipline:common-1.0.0") : throw new ArgumentException("specTypeId is not a measurable spec identifier. See UnitUtils.IsMeasurableSpec(ForgeTypeId).");
    public static bool IsUnit(ForgeTypeId unitTypeId) => unitTypeId.TypeId.StartsWith("autodesk.unit.unit:", StringComparison.Ordinal);
    public static bool IsSymbol(ForgeTypeId symbolTypeId) => symbolTypeId.TypeId.StartsWith("autodesk.unit.symbol:", StringComparison.Ordinal);
    public static IList<ForgeTypeId> GetAllDisciplines() => ApiIdentifiers.GetTypeIds("DisciplineTypeId");
}

/// <summary>The checks of the types of data.</summary>
public static class SpecUtils
{
    public static bool IsSpec(ForgeTypeId specTypeId) => specTypeId.TypeId.StartsWith("autodesk.spec", StringComparison.Ordinal) && !specTypeId.TypeId.StartsWith("autodesk.spec.discipline", StringComparison.Ordinal);
}

/// <summary>The checks of the identifiers of the parameters.</summary>
public static class ParameterUtils
{
    public static bool IsBuiltInParameter(ForgeTypeId parameterTypeId) => parameterTypeId.TypeId.StartsWith("autodesk.revit.parameter:", StringComparison.Ordinal);
    public static bool IsBuiltInGroup(ForgeTypeId groupTypeId) => groupTypeId.TypeId.StartsWith("autodesk.parameter.group:", StringComparison.Ordinal);
}

/// <summary>The names that Revit shows for the identifiers.</summary>
public static class LabelUtils
{
    public static string GetLabelFor(BuiltInParameter builtInParam) => ApiIdentifiers.GetLabel(builtInParam);
    public static string GetLabelFor(BuiltInCategory builtInCategory) => ApiIdentifiers.FindLabel(builtInCategory) ?? throw new ArgumentException("The category has no label.");
    public static string GetLabelForBuiltInParameter(ForgeTypeId parameterTypeId) => ApiIdentifiers.GetLabel(parameterTypeId);
    public static string GetLabelForDiscipline(ForgeTypeId disciplineTypeId) => ApiIdentifiers.GetLabel(disciplineTypeId);
    public static string GetLabelForGroup(ForgeTypeId groupTypeId) => ParameterGroup.GetLabel(groupTypeId);
    public static string GetLabelForSpec(ForgeTypeId specTypeId) => ApiIdentifiers.GetLabel(specTypeId);
    public static string GetLabelForSymbol(ForgeTypeId symbolTypeId) => ApiIdentifiers.GetLabel(symbolTypeId);
    public static string GetLabelForUnit(ForgeTypeId unitTypeId) => ApiIdentifiers.GetLabel(unitTypeId);
}
