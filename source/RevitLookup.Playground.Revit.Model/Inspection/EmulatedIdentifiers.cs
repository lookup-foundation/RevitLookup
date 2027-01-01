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
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Playground.Revit.Model.Parameters;
using RevitLookup.Playground.Revit.Model.Registries;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Finds the identifiers of the emulated version of Revit.
/// </summary>
/// <param name="revitVersion">The year of Revit.</param>
internal sealed class EmulatedIdentifiers(int revitVersion) : IRevitIdentifiers<Document>
{
    private readonly IReadOnlyList<IdentifierClass> _classes = ApiIdentifiers.GetClasses(revitVersion);

    /// <inheritdoc />
    public IReadOnlyList<IdentifierClass> Classes => field ??= [.. _classes.Select(static identifierClass => identifierClass with { Identifiers = [.. identifierClass.Identifiers.Select(identifier => identifier with { Value = IsNumber(identifier) ? identifier.Value : null, Label = null })] })];

    /// <inheritdoc />
    public ApiIdentifier Read(string className, ApiIdentifier identifier)
    {
        return Find($"{className}.{identifier.Name}") ?? identifier;
    }

    /// <inheritdoc />
    public object? FindObject(string path, Document? document)
    {
        if (Find(path) is not { } identifier)
        {
            return null;
        }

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
