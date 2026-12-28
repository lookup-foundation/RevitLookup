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

namespace RevitLookup.Inspection.Values;

/// <summary>
///     Represents the settings of a unit that determine the text of a quantity.
/// </summary>
/// <param name="UnitTypeId">The identifier of the unit.</param>
/// <param name="SymbolTypeId">The identifier of the symbol.</param>
/// <param name="Accuracy">The smallest difference between two texts of a unit without a symbol.</param>
/// <param name="HasSuppressedSpaces"><see langword="true" /> if the text has no spaces between feet and inches; otherwise, <see langword="false" />.</param>
/// <param name="HasSuppressedZeros"><see langword="true" /> if the text of a length below one foot has no feet; otherwise, <see langword="false" />.</param>
internal readonly record struct UnitFormat(string UnitTypeId, string SymbolTypeId, double Accuracy, bool HasSuppressedSpaces, bool HasSuppressedZeros)
{
    /// <summary>
    ///     Creates a <see cref="UnitFormat" /> from the settings of Revit.
    /// </summary>
    /// <param name="options">The settings of the unit.</param>
    /// <returns>The <see cref="UnitFormat" />.</returns>
    public static UnitFormat Create(FormatOptions options)
    {
        return new UnitFormat(options.GetUnitTypeId().TypeId, options.GetSymbolTypeId().TypeId, options.Accuracy, options.SuppressSpaces, options.SuppressLeadingZeros);
    }
}
