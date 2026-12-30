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

using RevitLookup.Playground.Revit.Model.Units;

namespace Autodesk.Revit.DB;

/// <summary>The units of a document.</summary>
public class Units : IDisposable
{
    internal readonly ProjectUnits m_proxy;

    public Units(UnitSystem unitSystem) : this(unitSystem is UnitSystem.Metric ? ProjectUnits.Metric : ProjectUnits.Imperial)
    {
    }

    internal Units(ProjectUnits units)
    {
        m_proxy = units;
    }

    public DecimalSymbol DecimalSymbol { get => DecimalSymbol.Dot; set { } }
    public DigitGroupingSymbol DigitGroupingSymbol { get => DigitGroupingSymbol.Comma; set { } }
    public FormatOptions GetFormatOptions(ForgeTypeId specTypeId) => new(m_proxy.GetUnit(specTypeId));
    public void Dispose() { }
}

/// <summary>The format of the values of one type of data.</summary>
public class FormatOptions : IDisposable
{
    internal readonly SampleUnit m_proxy;

    public FormatOptions() : this(SampleUnit.Millimeters)
    {
    }

    internal FormatOptions(SampleUnit unit)
    {
        m_proxy = unit;
    }

    public double Accuracy => m_proxy.Accuracy;
    public bool SuppressSpaces => false;
    public bool SuppressLeadingZeros => false;
    public static IList<ForgeTypeId> GetValidSymbols(ForgeTypeId unitTypeId) => [new ForgeTypeId(""), .. SampleUnit.Get(unitTypeId).SymbolTypeId is { } symbolTypeId ? new[] { symbolTypeId } : []];
    public ForgeTypeId GetUnitTypeId() => m_proxy.UnitTypeId;
    public ForgeTypeId GetSymbolTypeId() => new("");
    public void Dispose() { }
}

/// <summary>The conversion between a value and its text.</summary>
public static class UnitFormatUtils
{
    public static string Format(Units units, ForgeTypeId specTypeId, double value, bool forEditing) => units.m_proxy.GetUnit(specTypeId).Format(value);

    public static bool TryParse(Units units, ForgeTypeId specTypeId, string stringToParse, out double value, out string message)
    {
        var isParsed = units.m_proxy.TryParse(stringToParse, specTypeId, out value);
        message = isParsed ? "" : "The text is not a number with a unit.";
        return isParsed;
    }
}
