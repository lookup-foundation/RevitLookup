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

using RevitLookup.Backend.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Inspection.Values;

/// <summary>
///     Represents the units of this Revit and finds changes of the units of a document.
/// </summary>
internal sealed class RevitUnits : IRevitUnits<Document>
{
    private readonly List<(Document Document, Dictionary<string, UnitFormat> UsedFormats)> _projects = [];

    private Units? _imperialUnits;
    private Units? _metricUnits;

    /// <inheritdoc />
    public object GetSpecification(QuantityKind kind)
    {
        return kind switch
        {
            QuantityKind.Area => SpecTypeId.Area,
            QuantityKind.Volume => SpecTypeId.Volume,
            QuantityKind.Angle => SpecTypeId.Angle,
            _ => SpecTypeId.Length
        };
    }

    /// <inheritdoc />
    public QuantityFormat GetFormat(object specification, Document? document, UnitSystem unitSystem)
    {
        var specTypeId = (ForgeTypeId)specification;

        if (unitSystem is UnitSystem.Metric or UnitSystem.Imperial || (document ?? RevitContext.ActiveDocument) is not { } project)
        {
            return CreateFormat(specTypeId, unitSystem is UnitSystem.Imperial ? _imperialUnits ??= new Units(Autodesk.Revit.DB.UnitSystem.Imperial) : _metricUnits ??= new Units(Autodesk.Revit.DB.UnitSystem.Metric));
        }

        var units = project.GetUnits();
        var usedFormats = GetUsedFormats(project);

        if (!usedFormats.ContainsKey(specTypeId.TypeId))
        {
            usedFormats.Add(specTypeId.TypeId, UnitFormat.Create(units.GetFormatOptions(specTypeId)));
        }

        return CreateFormat(specTypeId, units);
    }

    /// <summary>
    ///     Compares the units of the responses with the current units of their document.
    /// </summary>
    /// <param name="document">The document that changed.</param>
    /// <returns><see langword="true" /> if a quantity of a previous response has another unit or another text; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     Only the Revit thread calls the method.
    ///     The next call compares the units with the current ones.
    /// </remarks>
    public bool Update(Document document)
    {
        var usedFormats = GetUsedFormats(document);
        if (usedFormats.Count == 0)
        {
            return false;
        }

        var units = document.GetUnits();
        var isChanged = false;

        foreach (var (specTypeId, usedFormat) in usedFormats.ToArray())
        {
            var format = UnitFormat.Create(units.GetFormatOptions(new ForgeTypeId(specTypeId)));
            isChanged |= format != usedFormat;
            usedFormats[specTypeId] = format;
        }

        return isChanged;
    }

    private Dictionary<string, UnitFormat> GetUsedFormats(Document document)
    {
        _projects.RemoveAll(static project => !project.Document.IsValidObject);

        if (_projects.Find(project => project.Document.Equals(document)) is { UsedFormats: { } usedFormats })
        {
            return usedFormats;
        }

        var newFormats = new Dictionary<string, UnitFormat>();
        _projects.Add((document, newFormats));

        return newFormats;
    }

    private static QuantityFormat CreateFormat(ForgeTypeId specTypeId, Units units)
    {
        var options = units.GetFormatOptions(specTypeId);
        var unitTypeId = options.GetUnitTypeId();
        var symbol = GetSymbol(options, unitTypeId);

        return new QuantityFormat(
            symbol ?? LabelUtils.GetLabelForUnit(unitTypeId),
            options.Accuracy,
            HasUnit: unitTypeId != UnitTypeId.General && unitTypeId != UnitTypeId.Fixed,
            value => UnitUtils.ConvertFromInternalUnits(value, unitTypeId),
            symbol is null ? value => UnitFormatUtils.Format(units, specTypeId, value, forEditing: false) : null);
    }

    /// <summary>
    ///     Returns the symbol of a unit, also if the document hides it.
    /// </summary>
    private static string? GetSymbol(FormatOptions options, ForgeTypeId unitTypeId)
    {
        var symbolTypeId = options.GetSymbolTypeId();

        if (symbolTypeId.Empty())
        {
            symbolTypeId = FormatOptions.GetValidSymbols(unitTypeId).FirstOrDefault(static validSymbolTypeId => !validSymbolTypeId.Empty());
        }

        return symbolTypeId is null ? null : LabelUtils.GetLabelForSymbol(symbolTypeId);
    }
}
