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
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents the units of a fake Revit.
/// </summary>
/// <remarks>The specification of a number is its <see cref="QuantityKind" />. The specification <see cref="General" /> has no unit.</remarks>
internal sealed class FakeRevitUnits : IRevitUnits<SampleDocument>
{
    /// <summary>
    ///     The specification of a number that Revit shows without a unit.
    /// </summary>
    public const string General = "General";

    /// <summary>
    ///     The length of a foot in millimeters.
    /// </summary>
    public const double MillimetersInFoot = 304.8;

    /// <inheritdoc />
    public object GetSpecification(QuantityKind kind)
    {
        return kind;
    }

    /// <inheritdoc />
    /// <remarks>An area has a unit without a symbol. The unit of an angle is the name of the document.</remarks>
    public QuantityFormat GetFormat(object specification, SampleDocument? document, QuantityUnitSystem quantityUnitSystem)
    {
        return specification switch
        {
            QuantityKind.Length when quantityUnitSystem is QuantityUnitSystem.Imperial => new QuantityFormat("ft", Accuracy: 0.01, HasUnit: true, static value => value, Format: null),
            QuantityKind.Length => new QuantityFormat("mm", Accuracy: 1, HasUnit: true, static value => value * MillimetersInFoot, Format: null),
            QuantityKind.Area => new QuantityFormat("Square feet", Accuracy: 1, HasUnit: true, static value => value, static value => string.Format(CultureInfo.InvariantCulture, "about {0} square feet", value)),
            QuantityKind.Angle => new QuantityFormat(document?.Id ?? "No document", Accuracy: 1, HasUnit: true, static value => value, Format: null),
            _ => new QuantityFormat("General", Accuracy: 1, HasUnit: specification is not General, static value => value, Format: null)
        };
    }
}
