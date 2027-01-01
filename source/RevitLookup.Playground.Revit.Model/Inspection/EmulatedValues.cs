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

using System.Reflection;
using System.Windows.Media;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Descriptors;
using RevitLookup.Playground.Revit.Model.Registries;
using RevitLookup.Playground.Revit.Model.Units;
using Color = Autodesk.Revit.DB.Color;
using DrawingColor = System.Drawing.Color;
using MediaColor = System.Windows.Media.Color;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Reads the values of the emulated Revit.
/// </summary>
internal sealed class EmulatedValues : IRevitValues
{
    /// <inheritdoc />
    public InspectedValue? ConvertValue(object value)
    {
        return value switch
        {
            Color { IsValid: true } color => ConvertColor(DrawingColor.FromArgb(color.Red, color.Green, color.Blue)),
            MediaColor color => ConvertColor(DrawingColor.FromArgb(color.A, color.R, color.G, color.B)),
            SolidColorBrush { Color: var color } brush => ConvertColor(DrawingColor.FromArgb((int)Math.Round(color.A * brush.Opacity), color.R, color.G, color.B)),
            ForgeTypeId typeId => new ForgeTypeIdValue { Id = typeId.TypeId, Label = ApiIdentifiers.GetLabel(typeId), Text = typeId.TypeId },
            ElementId elementId when elementId == ElementId.InvalidElementId => new InvalidElementIdValue { Text = elementId.ToString() },
            _ => null
        };
    }

    /// <inheritdoc />
    public (double X, double Y, double Z, bool IsDirection)? GetCoordinates(object value)
    {
        return value is XYZ point ? (point.X, point.Y, point.Z, point.IsUnitLength()) : null;
    }

    /// <inheritdoc />
    public object? FindSpecification(object owner, MemberInfo? member)
    {
        return owner is Parameter { m_proxy.Value: SampleQuantity quantity } && member?.Name == nameof(Parameter.AsDouble) ? quantity.Kind : null;
    }

    /// <inheritdoc />
    public (double Value, object Specification)? GetQuantity(Descriptor? descriptor)
    {
        return descriptor is SampleDescriptor { Quantity: { } quantity } ? (quantity.InternalValue, quantity.Kind) : null;
    }

    /// <inheritdoc />
    public bool IsColor(Type type)
    {
        return type == typeof(Color);
    }

    private static ColorValue ConvertColor(DrawingColor color)
    {
        var text = ValueText.FormatColor(color);

        return new ColorValue { Hex = text, Text = text };
    }
}
