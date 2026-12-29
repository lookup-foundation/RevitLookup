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
using System.Numerics;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Calls;

/// <summary>
///     Represents the field of an argument.
/// </summary>
/// <remarks>The field recognizes the notation of the frequent types. Revit validates the texts of the other ones and the collections.</remarks>
internal sealed class ArgumentInput : TextInput
{
    private const string BooleanType = "System.Boolean";
    private const string CategoryType = "Autodesk.Revit.DB.Category";
    private const string DocumentType = "Autodesk.Revit.DB.Document";
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";
    private const string ForgeTypeIdType = "Autodesk.Revit.DB.ForgeTypeId";
    private const string NullText = "null";
    private const string PointType = "Autodesk.Revit.DB.XYZ";
    private const string RevitNamespace = "Autodesk.";
    private const string SurfacePointType = "Autodesk.Revit.DB.UV";
    private const string TextType = "System.String";

    private static readonly string[] BooleanOptions = ["true", "false"];

    private readonly MemberParameter _parameter;

    private ArgumentInput(MemberParameter parameter)
    {
        _parameter = parameter;
        Limitation = FindLimitation(parameter);
    }

    /// <summary>
    ///     Gets the text for the call.
    /// </summary>
    public string Argument => Text ?? string.Empty;

    /// <summary>
    ///     Gets the reason why no text describes a value of the parameter, or <see langword="null" />.
    /// </summary>
    public string? Limitation { get; }

    /// <summary>
    ///     Gets a value indicating whether a person can enter or select a value.
    /// </summary>
    public bool IsSupported => Limitation is null;

    /// <summary>
    ///     Creates an <see cref="ArgumentInput" /> for a parameter of a method.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The <see cref="ArgumentInput" /> with the default value of the parameter.</returns>
    /// <remarks>An empty text selects the document of the object for a parameter of the type <c>Document</c>.</remarks>
    public static ArgumentInput Create(MemberParameter parameter)
    {
        var itemType = TypeName.FindItemType(parameter.Type);
        var options = parameter.Type is BooleanType ? BooleanOptions : parameter.Options;

        return new ArgumentInput(parameter)
        {
            Name = parameter.Name,
            Options = options switch
            {
                null or [] => null,
                _ when itemType is not null => null,
                // The default value of flags can be a combination without a separate name
                _ when parameter.DefaultValue is { } defaultValue && !options.Contains(defaultValue) => [defaultValue, .. options],
                _ => options
            },
            Placeholder = options is [] ? "Not supported" : itemType is not null ? DescribeItems(itemType, options) : DescribeValue(parameter.Type),
            Text = options is [] ? null : parameter.DefaultValue
        };
    }

    /// <summary>
    ///     Finds the reason why no text describes a value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The reason, or <see langword="null" /> if a person can assign the parameter.</returns>
    public static string? FindLimitation(MemberParameter parameter)
    {
        return parameter switch
        {
            { Options: not [] } => null,
            _ when parameter.Type.EndsWith('&') => "Only a C# script can pass an argument by reference.",
            _ => $"Only a C# script can pass an argument of the type {TypeName.Shorten(parameter.Type)}."
        };
    }

    /// <summary>
    ///     Determines whether the text describes a value of the parameter.
    /// </summary>
    /// <returns><see langword="true" /> if the call accepts the text; <see langword="false" /> if the field shows the reason.</returns>
    public bool Validate()
    {
        ShowError(FindError());

        return !HasErrors;
    }

    private static string DescribeValue(string type)
    {
        return type switch
        {
            CategoryType => "Category ID",
            DocumentType => "Document of the object",
            PointType => "0, 0, 1",
            SurfacePointType => "0.5, 0.5",
            ForgeTypeIdType => "ForgeTypeId",
            _ when type is ElementIdType || type.StartsWith(RevitNamespace, StringComparison.Ordinal) => "Element ID",
            _ => TypeName.Shorten(type)
        };
    }

    private static string DescribeItems(string itemType, IReadOnlyList<string>? options)
    {
        return itemType switch
        {
            _ when options is [var firstOption, var secondOption, ..] => $"{firstOption}, {secondOption}",
            BooleanType => "true, false",
            CategoryType => "-2000011, -2000014",
            PointType => "(0, 0, 1), (1, 0, 0)",
            SurfacePointType => "(0, 0), (0.5, 0.5)",
            _ when itemType is ElementIdType || itemType.StartsWith(RevitNamespace, StringComparison.Ordinal) && itemType is not ForgeTypeIdType => "1001, 1002",
            _ => $"{TypeName.Shorten(itemType)}, {TypeName.Shorten(itemType)}"
        };
    }

    private string? FindError()
    {
        if (_parameter.Type is TextType or DocumentType || TypeName.FindItemType(_parameter.Type) is not null || Text is not null && Text == _parameter.DefaultValue)
        {
            return null;
        }

        return _parameter.Type switch
        {
            _ when Options is not null => Text is null ? "Select a value." : null,
            "System.Byte" => IsNumber<byte>(NumberStyles.Integer) ? null : "Enter a whole number from 0 to 255.",
            "System.Int16" => IsNumber<short>(NumberStyles.Integer) ? null : "Enter a whole number from -32768 to 32767.",
            "System.Int32" => IsNumber<int>(NumberStyles.Integer) ? null : "Enter a whole number from -2147483648 to 2147483647.",
            "System.Int64" => IsNumber<long>(NumberStyles.Integer) ? null : "Enter a whole number.",
            "System.Double" or "System.Single" => IsNumber<double>(NumberStyles.Float) ? null : "Enter a number, for example 3.28.",
            "System.Guid" => Guid.TryParse(Text, out _) ? null : "Enter a GUID.",
            ElementIdType => Text is NullText || IsNumber<long>(NumberStyles.AllowLeadingSign) ? null : "Enter the ID of an element.",
            CategoryType => Text is NullText || IsNumber<long>(NumberStyles.AllowLeadingSign) ? null : "Enter the ID of a category.",
            PointType => Text is NullText || HasCoordinates(count: 3) ? null : "Enter three numbers with commas between them, for example 0, 0, 1.",
            SurfacePointType => Text is NullText || HasCoordinates(count: 2) ? null : "Enter two numbers with a comma between them, for example 0.5, 0.5.",
            _ => string.IsNullOrEmpty(Text) ? "Enter a value." : null
        };
    }

    private bool IsNumber<TNumber>(NumberStyles style) where TNumber : INumberBase<TNumber>
    {
        return TNumber.TryParse(Text, style, CultureInfo.InvariantCulture, out _);
    }

    private bool HasCoordinates(int count)
    {
        // Revit writes the coordinates of a point in parentheses
        var coordinates = (Argument is ['(', .., ')'] ? Argument[1..^1] : Argument).Split(',');

        return coordinates.Length == count && coordinates.All(coordinate => double.TryParse(coordinate, NumberStyles.Float, CultureInfo.InvariantCulture, out _));
    }
}
