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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Returns the units of the emulated Revit.
/// </summary>
/// <param name="session">The session with the active document.</param>
/// <remarks>The specification of a number is its <see cref="QuantityKind" />.</remarks>
internal sealed class EmulatedUnits(SampleSession session) : IRevitUnits<Document>
{
    /// <inheritdoc />
    public object GetSpecification(QuantityKind kind)
    {
        return kind;
    }

    /// <inheritdoc />
    public QuantityFormat GetFormat(object specification, Document? document, QuantityUnitSystem quantityUnitSystem)
    {
        var units = quantityUnitSystem switch
        {
            QuantityUnitSystem.Metric => ProjectUnits.Metric,
            QuantityUnitSystem.Imperial => ProjectUnits.Imperial,
            _ => (document?.m_proxy ?? session.ActiveDocument)?.Units ?? ProjectUnits.Metric
        };

        var unit = units.GetUnit((QuantityKind)specification);

        return new QuantityFormat(unit.Name, unit.Accuracy, HasUnit: true, unit.FromInternal, unit.HasNotation ? unit.Format : null);
    }
}
