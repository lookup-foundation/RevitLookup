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
using System.Reflection;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Descriptors;
using RevitLookup.Descriptors.Appearance;
using DrawingColor = System.Drawing.Color;
using MediaColor = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Inspection.Values;

/// <summary>
///     Represents the values that the members in this Revit return.
/// </summary>
/// <param name="units">The units of the quantities.</param>
internal sealed class RevitValues(RevitUnits units) : IRevitValues<Document>
{
    /// <inheritdoc />
    /// <remarks>The method also converts the values of WPF and <c>System.Drawing</c>.</remarks>
    public InspectedValue? ConvertValue(object value)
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
            Color { IsValid: true } color => ConvertColor(DrawingColor.FromArgb(color.Red, color.Green, color.Blue)),
            MediaColor color => ConvertColor(DrawingColor.FromArgb(color.A, color.R, color.G, color.B)),
            DrawingColor color => ConvertColor(color),
            // Only the thread that created a brush reads it before Freeze()
            SolidColorBrush brush when brush.CheckAccess() => ConvertBrush(brush),
            ForgeTypeId typeId => new ForgeTypeIdValue { Id = typeId.TypeId, Label = GetLabel(typeId), Text = typeId.TypeId },
            ElementId elementId when elementId == ElementId.InvalidElementId => new InvalidElementIdValue { Text = elementId.ToString() },
            ModelPath modelPath => ConvertPath(modelPath),
            _ => null
        };
    }

    /// <inheritdoc />
    /// <remarks>The Revit API states a specification only for a parameter.</remarks>
    public QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, Document? document, UnitSystem unitSystem)
    {
        return owner is Parameter parameter && document is not null && member?.Name == nameof(Parameter.AsDouble)
            ? units.CreateConverter(unitSystem, document).Convert(value, parameter.Definition)
            : null;
    }

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(Descriptor? descriptor, Document? document, UnitSystem unitSystem)
    {
        return descriptor is IDescriptorMeasurer { Quantity: var (value, specTypeId) } ? units.CreateConverter(unitSystem, document).Convert(value, specTypeId) : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<QuantityValue>? ConvertCoordinates(object value, Document? document, UnitSystem unitSystem)
    {
        return value is XYZ point ? units.CreateConverter(unitSystem, document).Convert(point) : null;
    }

    /// <inheritdoc />
    public ConvertNumberResult ConvertNumber(double value, Document? document, UnitSystem unitSystem)
    {
        var converter = units.CreateConverter(unitSystem, document);

        return new ConvertNumberResult
        {
            Length = converter.Convert(value, SpecTypeId.Length),
            Area = converter.Convert(value, SpecTypeId.Area),
            Volume = converter.Convert(value, SpecTypeId.Volume),
            Angle = converter.Convert(value, SpecTypeId.Angle)
        };
    }

    /// <inheritdoc />
    public bool IsColor(Type type)
    {
        return type == typeof(Color);
    }

    /// <summary>
    ///     Reads the value of a parameter in the units of its document.
    /// </summary>
    /// <param name="parameter">The parameter of an element.</param>
    /// <returns>The value as a person sees it in Revit.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public static ProjectValue ReadParameter(Parameter parameter)
    {
        if (!parameter.HasValue)
        {
            return new ProjectValue(string.Empty);
        }

        return parameter.StorageType switch
        {
            StorageType.String => new ProjectValue(parameter.AsString() ?? string.Empty),
            StorageType.Double => ReadNumber(parameter),
            // The text of a list or of a check box isn't a number
            StorageType.Integer when parameter.AsValueString() is { Length: > 0 } text => new ProjectValue(text)
            {
                Number = double.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null
            },
            StorageType.Integer => new ProjectValue(ValueText.Format(parameter.AsInteger())) { Number = parameter.AsInteger() },
            _ => new ProjectValue(parameter.AsValueString() ?? string.Empty)
        };
    }

    /// <summary>
    ///     Returns the specification of a parameter.
    /// </summary>
    /// <param name="definition">The definition of the parameter.</param>
    /// <returns>The specification, or <see langword="null" /> if the parameter has no unit.</returns>
    public static ForgeTypeId? GetMeasurableSpec(Definition definition)
    {
#if REVIT2022_OR_GREATER
        var specTypeId = definition.GetDataType();
        var isMeasurable = UnitUtils.IsMeasurableSpec(specTypeId);
#else
        var specTypeId = definition.GetSpecTypeId();
        var isMeasurable = UnitUtils.IsSpec(specTypeId);
#endif

        return isMeasurable ? specTypeId : null;
    }

    private static ProjectValue ReadNumber(Parameter parameter)
    {
        var value = parameter.AsDouble();
        var text = parameter.AsValueString() ?? ValueText.FormatNumber(value);

        if (GetMeasurableSpec(parameter.Definition) is not { } specTypeId)
        {
            return new ProjectValue(text) { Number = value };
        }

        var formatOptions = parameter.Element.Document.GetUnits().GetFormatOptions(specTypeId);

        return new ProjectValue(text)
        {
            Number = UnitUtils.ConvertFromInternalUnits(value, formatOptions.GetUnitTypeId()),
            Accuracy = formatOptions.Accuracy
        };
    }

    private static ColorValue ConvertColor(DrawingColor color)
    {
        var hex = ColorFormatter.ToHexCode(color);

        return new ColorValue { Hex = hex, Text = hex };
    }

    /// <summary>
    ///     Converts the color of a brush.
    /// </summary>
    /// <remarks>
    ///     WPF <see href="https://learn.microsoft.com/dotnet/desktop/wpf/graphics-multimedia/wpf-brushes-overview#common-brush-features">multiplies</see> the alpha channel of the color by the opacity of the brush,
    ///     and it <see href="https://learn.microsoft.com/dotnet/api/system.windows.media.brush.opacity">treats</see> an opacity below 0 as 0 and an opacity above 1 as 1.
    /// </remarks>
    private static ColorValue ConvertBrush(SolidColorBrush brush)
    {
        var color = brush.Color;
        var opacity = Math.Max(0, Math.Min(1, brush.Opacity));

        return ConvertColor(DrawingColor.FromArgb((int)Math.Round(color.A * opacity), color.R, color.G, color.B));
    }

    private static FileValue ConvertPath(ModelPath modelPath)
    {
        var path = ModelPathUtils.ConvertModelPathToUserVisiblePath(modelPath);

        return new FileValue { Path = path, Text = path };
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
