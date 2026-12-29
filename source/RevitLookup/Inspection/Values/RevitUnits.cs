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

using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Inspection.Values;

/// <summary>
///     Selects the units of the quantities in the responses and finds changes of the units of a document.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class RevitUnits
{
    private readonly List<(Document Document, Dictionary<string, UnitFormat> UsedFormats)> _projects = [];

    private Units? _imperialUnits;
    private Units? _metricUnits;

    /// <summary>
    ///     Creates a <see cref="QuantityConverter" /> for a response.
    /// </summary>
    /// <param name="unitSystem">The units that the client requests.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if the object has none.</param>
    /// <returns>The <see cref="QuantityConverter" /> with the units of the document or with the default metric or imperial units of Revit.</returns>
    /// <remarks>For an object without a document, the active document determines the units. If no document is open, the units are metric.</remarks>
    public QuantityConverter CreateConverter(UnitSystem unitSystem, Document? document)
    {
        return unitSystem switch
        {
            UnitSystem.Metric => new QuantityConverter(_metricUnits ??= new Units(Autodesk.Revit.DB.UnitSystem.Metric)),
            UnitSystem.Imperial => new QuantityConverter(_imperialUnits ??= new Units(Autodesk.Revit.DB.UnitSystem.Imperial)),
            _ when (document ?? RevitContext.ActiveDocument) is { } project => new QuantityConverter(project.GetUnits(), GetUsedFormats(project)),
            _ => CreateConverter(UnitSystem.Metric, document)
        };
    }

    /// <summary>
    ///     Compares the units of the responses with the current units of their document.
    /// </summary>
    /// <param name="document">The document that changed.</param>
    /// <returns><see langword="true" /> if a quantity of a previous response has another unit or another text; otherwise, <see langword="false" />.</returns>
    /// <remarks>The next call compares the units with the current ones.</remarks>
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
}
