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
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Inspection.Identifiers;

/// <summary>
///     Finds the identifiers of the emulated version of Revit.
/// </summary>
/// <param name="revitVersion">The year of Revit.</param>
internal sealed class RevitIdentifiers(int revitVersion) : IRevitIdentifiers
{
    private readonly IReadOnlyList<IdentifierClass> _classes = ApiIdentifiers.GetClasses(revitVersion);

    /// <inheritdoc />
    public IReadOnlyList<IdentifierClass> Classes => field ??= [.. _classes.Select(static identifierClass => identifierClass with { Identifiers = [.. identifierClass.Identifiers.Select(identifier => identifier with { Value = IsNumber(identifier) ? identifier.Value : null, Label = null })] })];

    /// <inheritdoc />
    public ApiIdentifier Read(string className, ApiIdentifier identifier)
    {
        return Find($"{className}.{identifier.Name}") ?? identifier;
    }

    /// <summary>
    ///     Determines whether a path selects an identifier.
    /// </summary>
    /// <param name="path">The name of the class and the name of the identifier.</param>
    /// <returns><see langword="true" /> if the path selects an identifier; otherwise, <see langword="false" />.</returns>
    public bool Contains(string path)
    {
        return Find(path) is not null;
    }

    /// <summary>
    ///     Returns the object of an identifier.
    /// </summary>
    /// <param name="path">The name of the class and the name of the identifier.</param>
    /// <param name="document">The active document, or <see langword="null" /> if no document is open.</param>
    /// <returns>The parameter, the category, or the identifier of the type.</returns>
    /// <exception cref="ContractException">The object requires a document, or the document has no such object.</exception>
    public object GetObject(string path, Document? document)
    {
        var identifier = Find(path)!;
        if (!IsNumber(identifier))
        {
            return new ForgeTypeId(identifier.Value!);
        }

        if (document is null)
        {
            throw new ContractException(new DocumentClosedError());
        }

        var number = long.Parse(identifier.Value!, CultureInfo.InvariantCulture);
        object? documentObject = path.StartsWith(nameof(BuiltInCategory), StringComparison.Ordinal) ? Category.GetCategory(document, (BuiltInCategory)number)
            : identifier.Label is { } label ? new SampleParameter(element: null, label, (BuiltInParameter)number, StorageType.String, value: null).Object
            : null;

        return documentObject ?? throw new ContractException(new NotFoundError { MissingPart = path });
    }

    private ApiIdentifier? Find(string path)
    {
        return path.Split('.', count: 2) is [var className, var name] ? _classes.FirstOrDefault(identifierClass => identifierClass.Name == className)?.Identifiers.FirstOrDefault(identifier => identifier.Name == name) : null;
    }

    private static bool IsNumber(ApiIdentifier identifier)
    {
        return identifier.Value is ['-', ..];
    }
}
