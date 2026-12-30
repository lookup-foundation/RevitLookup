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
using System.Text.RegularExpressions;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Calls;

/// <summary>
///     Represents the field of an argument.
/// </summary>
/// <remarks>The field recognizes the notation of each type. Only Revit finds the elements, the categories, and the documents.</remarks>
internal sealed partial class ArgumentInput : TextInput
{
    private const string BooleanType = "System.Boolean";
    private const string CategoryType = "Autodesk.Revit.DB.Category";
    private const string DocumentType = "Autodesk.Revit.DB.Document";
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";
    private const string ForgeTypeIdType = "Autodesk.Revit.DB.ForgeTypeId";
    private const string NullableType = "System.Nullable`1[";
    private const string ClosedDocumentError = "Revit closed the document. Select another one.";
    private const string NullText = "null";
    private const string PointType = "Autodesk.Revit.DB.XYZ";
    private const string RevitNamespace = "Autodesk.";
    private const string SurfacePointType = "Autodesk.Revit.DB.UV";
    private const string TextType = "System.String";

    private static readonly string[] BooleanOptions = ["true", "false"];

    private readonly MemberParameter _parameter;

    /// <summary>
    ///     The documents that a person selects by their names, or an empty list for another type.
    /// </summary>
    private IReadOnlyList<OpenDocument> _documents = [];

    private ArgumentInput(MemberParameter parameter)
    {
        _parameter = parameter;
    }

    /// <summary>
    ///     Gets the text for the call.
    /// </summary>
    /// <value>The identifier of the selected document, or the text of another value.</value>
    public string Argument => _documents.FirstOrDefault(document => document.Name == Text)?.Id ?? Text ?? string.Empty;

    /// <summary>
    ///     Gets the reason why no text describes a value of the parameter, or <see langword="null" />.
    /// </summary>
    public required string? Limitation { get; init; }

    /// <summary>
    ///     Gets a value indicating whether a person can enter or select a value.
    /// </summary>
    public bool IsSupported => Limitation is null;

    /// <summary>
    ///     Creates an <see cref="ArgumentInput" /> for a parameter of a method.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="limitation">The reason why a person can't call the method with any arguments, or <see langword="null" />.</param>
    /// <returns>The <see cref="ArgumentInput" /> with the default value of the parameter.</returns>
    public static ArgumentInput Create(MemberParameter parameter, string? limitation = null)
    {
        var itemType = TypeName.FindItemType(parameter.Type);
        var options = parameter.Type is BooleanType ? BooleanOptions : parameter.Options;

        return new ArgumentInput(parameter)
        {
            Name = parameter.Name,
            Limitation = limitation ?? FindLimitation(parameter),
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
    ///     Offers the open documents for a parameter of the type <c>Document</c>.
    /// </summary>
    /// <param name="openDocuments">The documents in the order of their opening.</param>
    /// <param name="documentId">The identifier of the document of the object, or <see langword="null" /> if it is unknown.</param>
    /// <remarks>
    ///     The field selects the default value or the document of the object until a person selects another one.
    ///     If Revit closes the selected document, the field is empty and shows the reason.
    ///     A document with the name of an earlier one receives a number, for example <c>Project1 (2)</c>.
    /// </remarks>
    public void ShowDocuments(IReadOnlyList<OpenDocument> openDocuments, string? documentId)
    {
        if (_parameter.Type is not DocumentType)
        {
            return;
        }

        var namedDocuments = NumberNames(openDocuments);

        // An empty text selects the document of the object
        var ownDocument = Array.Find(namedDocuments, document => document.Id == documentId) ?? new OpenDocument { Id = string.Empty, Name = "Document of the object" };
        OpenDocument[] documents = [ownDocument, ..namedDocuments.Where(document => document != ownDocument)];

        if (_parameter.DefaultValue is { } defaultValue)
        {
            documents = [new OpenDocument { Id = defaultValue, Name = defaultValue }, ..documents];
        }

        if (documents.SequenceEqual(_documents))
        {
            return;
        }

        var previousDocument = _documents.FirstOrDefault(document => document.Name == Text);
        var selectedDocument = _documents.Count == 0 ? documents[0] : Array.Find(documents, document => document.Id == previousDocument?.Id);
        _documents = documents;
        Options = [..documents.Select(static document => document.Name)];
        Text = selectedDocument?.Name;

        if (selectedDocument is null)
        {
            ShowError(ClosedDocumentError);
        }
    }

    /// <summary>
    ///     Shows that Revit has no object for the text.
    /// </summary>
    /// <param name="missingText">The text of the argument that Revit rejected.</param>
    /// <returns><see langword="true" /> if this field contains the text; otherwise, <see langword="false" />.</returns>
    public bool TryReject(string missingText)
    {
        var type = TypeName.FindItemType(_parameter.Type) ?? _parameter.Type;
        if (Argument != missingText || !type.StartsWith(RevitNamespace, StringComparison.Ordinal))
        {
            return false;
        }

        ShowError(type switch
        {
            DocumentType when missingText.Length == 0 => "The object belongs to no document. Select one of the open documents.",
            DocumentType => ClosedDocumentError,
            _ => $"The document doesn't contain an object of the class {TypeName.Shorten(type)} with the ID {missingText}."
        });

        return true;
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

    private static OpenDocument[] NumberNames(IReadOnlyList<OpenDocument> documents)
    {
        var names = documents.Select(static document => document.Name).ToHashSet();
        var previousNames = new HashSet<string>();

        return [..documents.Select(document => previousNames.Add(document.Name) ? document : document with { Name = NumberName(document.Name, names) })];
    }

    private static string NumberName(string name, HashSet<string> names)
    {
        var number = 2;
        while (!names.Add($"{name} ({number})"))
        {
            number++;
        }

        return $"{name} ({number})";
    }

    private static string DescribeValue(string type)
    {
        return type switch
        {
            CategoryType => "Category ID",
            DocumentType => "Document",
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
        if (Options is not null)
        {
            return Text is null ? "Select a value." : null;
        }

        if (Text is not null && Text == _parameter.DefaultValue)
        {
            return null;
        }

        return TypeName.FindItemType(_parameter.Type) is { } itemType && Text is not NullText
            ? SplitItems(Argument).Select(item => FindError(itemType, item)).FirstOrDefault(static error => error is not null)
            : FindError(_parameter.Type, Argument);
    }

    private string? FindError(string type, string text)
    {
        return type switch
        {
            TextType => null,
            _ when type.StartsWith(NullableType, StringComparison.Ordinal) => text is NullText ? null : FindError(type[NullableType.Length..^1], text),
            _ when _parameter.Options is { } names => names.Contains(text) ? null : $"Enter the names of the values of {TypeName.Shorten(type)} with commas between them.",
            BooleanType => bool.TryParse(text, out _) ? null : "Enter true or false.",
            "System.Byte" => FindNumberError<byte>(text),
            "System.SByte" => FindNumberError<sbyte>(text),
            "System.Int16" => FindNumberError<short>(text),
            "System.UInt16" => FindNumberError<ushort>(text),
            "System.Int32" => FindNumberError<int>(text),
            "System.UInt32" => FindNumberError<uint>(text),
            "System.Int64" => FindNumberError<long>(text),
            "System.UInt64" => FindNumberError<ulong>(text),
            "System.Double" or "System.Single" or "System.Decimal" => IsNumber<double>(text, NumberStyles.Float) ? null : "Enter a number, for example 3.28.",
            "System.Char" => text.Length == 1 ? null : "Enter one character.",
            "System.DateTime" => DateTime.TryParse(text, CultureInfo.InvariantCulture, out _) ? null : "Enter a date, for example 2027-01-31.",
            "System.Guid" => Guid.TryParse(text, out _) ? null : "Enter a GUID.",
            ElementIdType => text is NullText || IsNumber<long>(text, NumberStyles.AllowLeadingSign) ? null : "Enter the ID of an element.",
            CategoryType => text is NullText || IsNumber<long>(text, NumberStyles.AllowLeadingSign) ? null : "Enter the ID of a category.",
            PointType => text is NullText || HasCoordinates(text, count: 3) ? null : "Enter three numbers with commas between them, for example 0, 0, 1.",
            SurfacePointType => text is NullText || HasCoordinates(text, count: 2) ? null : "Enter two numbers with a comma between them, for example 0.5, 0.5.",
            _ => text.Length == 0 ? "Enter a value." : null
        };
    }

    private static string? FindNumberError<TNumber>(string text) where TNumber : INumberBase<TNumber>, IMinMaxValue<TNumber>
    {
        return IsNumber<TNumber>(text, NumberStyles.Integer) ? null : string.Create(CultureInfo.InvariantCulture, $"Enter a whole number from {TNumber.MinValue} to {TNumber.MaxValue}.");
    }

    private static bool IsNumber<TNumber>(string text, NumberStyles style) where TNumber : INumberBase<TNumber>
    {
        return TNumber.TryParse(text, style, CultureInfo.InvariantCulture, out _);
    }

    private static string[] SplitItems(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? [] : SeparatorPattern.Split(text.Trim());
    }

    private static bool HasCoordinates(string text, int count)
    {
        // Revit writes the coordinates of a point in parentheses
        var coordinates = (text is ['(', .., ')'] ? text[1..^1] : text).Split(',');

        return coordinates.Length == count && coordinates.All(static coordinate => IsNumber<double>(coordinate, NumberStyles.Float));
    }

    /// <summary>
    ///     Gets the pattern of a comma between two items. The commas inside parentheses belong to an item.
    /// </summary>
    [GeneratedRegex(@"\s*,\s*(?![^(]*\))")]
    private static partial Regex SeparatorPattern { get; }
}
