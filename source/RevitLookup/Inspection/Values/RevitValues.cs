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

using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Inspection.Values;

/// <summary>
///     Converts the values of the Revit API that have their own kind in the contract.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal static class RevitValues
{
    /// <summary>
    ///     Converts a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The converted value, or <see langword="null" /> if the contract has no kind for the type.</returns>
    public static InspectedValue? Convert(object value)
    {
        return value switch
        {
            XYZ point => new VectorValue
            {
                X = point.X,
                Y = point.Y,
                Z = point.Z,
                Text = $"{ValueText.FormatNumber(point.X)}, {ValueText.FormatNumber(point.Y)}, {ValueText.FormatNumber(point.Z)}"
            },
            Color { IsValid: true } color => ConvertColor(color),
            ForgeTypeId typeId => new ForgeTypeIdValue { Id = typeId.TypeId, Label = GetLabel(typeId), Text = typeId.TypeId },
            ElementId elementId when elementId == ElementId.InvalidElementId => new InvalidElementIdValue { Text = elementId.ToString() },
            ModelPath modelPath => ConvertPath(modelPath),
            _ => null
        };
    }

    /// <summary>
    ///     Converts the number of a parameter to the unit that the document shows.
    /// </summary>
    /// <param name="value">The number in the internal unit.</param>
    /// <param name="definition">The definition of the parameter.</param>
    /// <param name="document">The document with the units.</param>
    /// <returns>The number with its unit, or <see langword="null" /> if the parameter has no unit.</returns>
    public static QuantityValue? ConvertQuantity(double value, Definition definition, Document document)
    {
#if REVIT2022_OR_GREATER
        var specTypeId = definition.GetDataType();
        var isMeasurable = UnitUtils.IsMeasurableSpec(specTypeId);
#else
        var specTypeId = definition.GetSpecTypeId();
        var isMeasurable = UnitUtils.IsSpec(specTypeId);
#endif

        if (!isMeasurable || double.IsNaN(value) || double.IsInfinity(value))
        {
            return null;
        }

        var units = document.GetUnits();
        var formatOptions = units.GetFormatOptions(specTypeId);
        var unitTypeId = formatOptions.GetUnitTypeId();

        if (unitTypeId == UnitTypeId.General || unitTypeId == UnitTypeId.Fixed)
        {
            return null;
        }

        var convertedValue = UnitUtils.ConvertFromInternalUnits(value, unitTypeId);
        var symbol = GetSymbol(formatOptions, unitTypeId);

        return new QuantityValue
        {
            Value = convertedValue,
            Unit = symbol ?? LabelUtils.GetLabelForUnit(unitTypeId),
            InternalValue = value,
            // A unit without a symbol has its own notation, for example feet and fractional inches
            Text = symbol is null ? UnitFormatUtils.Format(units, specTypeId, value, forEditing: false) : $"{ValueText.FormatConvertedNumber(convertedValue)} {symbol}"
        };
    }

    private static ColorValue ConvertColor(Color color)
    {
        var hex = $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}";

        return new ColorValue { Hex = hex, Text = hex };
    }

    private static FileValue ConvertPath(ModelPath modelPath)
    {
        var path = ModelPathUtils.ConvertModelPathToUserVisiblePath(modelPath);

        return new FileValue { Path = path, Text = path };
    }

    /// <summary>
    ///     Returns the symbol of a unit, also if the document hides it.
    /// </summary>
    private static string? GetSymbol(FormatOptions formatOptions, ForgeTypeId unitTypeId)
    {
        var symbolTypeId = formatOptions.GetSymbolTypeId();

        if (symbolTypeId.Empty())
        {
            symbolTypeId = FormatOptions.GetValidSymbols(unitTypeId).FirstOrDefault(static validSymbolTypeId => !validSymbolTypeId.Empty());
        }

        return symbolTypeId is null ? null : LabelUtils.GetLabelForSymbol(symbolTypeId);
    }

    private static string GetLabel(ForgeTypeId typeId)
    {
        return typeId switch
        {
            _ when UnitUtils.IsUnit(typeId) => LabelUtils.GetLabelForUnit(typeId),
            _ when UnitUtils.IsSymbol(typeId) => LabelUtils.GetLabelForSymbol(typeId),
#if REVIT2022_OR_GREATER
            _ when SpecUtils.IsSpec(typeId) || Category.IsBuiltInCategory(typeId) => LabelUtils.GetLabelForSpec(typeId),
            _ when ParameterUtils.IsBuiltInParameter(typeId) => LabelUtils.GetLabelForBuiltInParameter(typeId),
            _ when ParameterUtils.IsBuiltInGroup(typeId) => LabelUtils.GetLabelForGroup(typeId),
            _ when UnitUtils.GetAllDisciplines().Contains(typeId) => LabelUtils.GetLabelForDiscipline(typeId),
#else
            _ when UnitUtils.IsSpec(typeId) => LabelUtils.GetLabelForSpec(typeId),
#endif
            _ => typeId.TypeId
        };
    }
}
