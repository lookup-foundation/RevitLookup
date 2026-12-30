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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Calls;

/// <summary>
///     Represents the field of an argument.
/// </summary>
/// <remarks>The kind of the argument determines the field. Only Revit validates a text.</remarks>
internal sealed class ArgumentInput : TextInput
{
    private readonly MemberParameter _parameter;

    /// <summary>
    ///     The documents that a person selects by their names, or an empty list for another kind.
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
        var isSupported = parameter.Kind is not ArgumentKind.Unsupported;

        return new ArgumentInput(parameter)
        {
            Name = parameter.Name,
            Limitation = limitation ?? FindLimitation(parameter),
            Options = parameter switch
            {
                { IsCollection: true } or { Options: null } => null,
                // The default value of flags can be a combination without a separate name
                { DefaultValue: { } defaultValue, Options: var options } when !options.Contains(defaultValue) => [defaultValue, ..options],
                _ => parameter.Options
            },
            Placeholder = isSupported ? parameter.IsCollection ? DescribeItems(parameter) : DescribeValue(parameter) : "Not supported",
            Text = isSupported ? parameter.DefaultValue : null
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
            { Kind: not ArgumentKind.Unsupported } => null,
            _ when parameter.Type.EndsWith('&') => "Only a C# script can pass an argument by reference.",
            _ => $"Only a C# script can pass an argument of the type {TypeName.Shorten(parameter.Type)}."
        };
    }

    /// <summary>
    ///     Offers the open documents for a parameter of the kind <see cref="ArgumentKind.Document" />.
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
        if (_parameter.Kind is not ArgumentKind.Document)
        {
            return;
        }

        var namedDocuments = NumberNames(openDocuments);

        // An empty text selects the document of the object
        var ownDocument = Array.Find(namedDocuments, document => document.Id == documentId) ?? new OpenDocument { Id = string.Empty, Name = "Document of the object", IsActive = false };
        OpenDocument[] documents = [ownDocument, ..namedDocuments.Where(document => document != ownDocument)];

        if (_parameter.DefaultValue is { } defaultValue)
        {
            documents = [new OpenDocument { Id = defaultValue, Name = defaultValue, IsActive = false }, ..documents];
        }

        if (documents.Select(static document => (document.Id, document.Name)).SequenceEqual(_documents.Select(static document => (document.Id, document.Name))))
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
            ShowError("Revit closed the document. Select another one.");
        }
    }

    /// <summary>
    ///     Shows the reason why Revit rejected the text.
    /// </summary>
    /// <param name="error">The reason.</param>
    public void Reject(string error)
    {
        ShowError(error);
    }

    /// <summary>
    ///     Determines whether a person selected a value from the list.
    /// </summary>
    /// <returns><see langword="true" /> if the field has a text or accepts any text; <see langword="false" /> if the field shows the reason.</returns>
    public bool Validate()
    {
        ShowError(Options is not null && Text is null ? "Select a value." : null);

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

    private static string DescribeValue(MemberParameter parameter)
    {
        return parameter.Kind switch
        {
            ArgumentKind.ElementId => "Element ID",
            ArgumentKind.CategoryId => "Category ID",
            ArgumentKind.Document => "Document",
            ArgumentKind.ForgeTypeId => "ForgeTypeId",
            ArgumentKind.Vector => "0, 0, 1",
            ArgumentKind.Uv => "0.5, 0.5",
            _ => TypeName.Shorten(parameter.Type)
        };
    }

    private static string DescribeItems(MemberParameter parameter)
    {
        return parameter.Kind switch
        {
            _ when parameter.Options is [var firstOption, var secondOption, ..] => $"{firstOption}, {secondOption}",
            ArgumentKind.Number => "1, 2",
            ArgumentKind.Date => "2027-01-31, 2027-02-28",
            ArgumentKind.Guid => "GUID, GUID",
            ArgumentKind.ElementId => "1001, 1002",
            ArgumentKind.CategoryId => "-2000011, -2000014",
            ArgumentKind.ForgeTypeId => "ForgeTypeId, ForgeTypeId",
            ArgumentKind.Vector => "(0, 0, 1), (1, 0, 0)",
            ArgumentKind.Uv => "(0, 0), (0.5, 0.5)",
            _ => "text, text"
        };
    }
}
