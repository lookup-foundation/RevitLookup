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
using Nice3point.Revit.Extensions;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Inspection.Identifiers;

/// <summary>
///     Represents the identifiers of this Revit.
/// </summary>
internal sealed class RevitIdentifiers : IRevitIdentifiers
{
    private readonly Lazy<IdentifierCatalog> _catalog = new(static () => new IdentifierCatalog(typeof(Document).Assembly));

    /// <inheritdoc />
    public IReadOnlyList<IdentifierClass> Classes => _catalog.Value.Classes;

    /// <inheritdoc />
    public ApiIdentifier Read(string className, ApiIdentifier identifier)
    {
        try
        {
            var value = ReadValue($"{className}.{identifier.Name}");

            if (value is ForgeTypeId typeId)
            {
                identifier = identifier with { Value = typeId.TypeId };
            }

            return identifier with { Label = ReadLabel(value, className) };
        }
        catch (Exception exception) when (exception is Autodesk.Revit.Exceptions.ApplicationException or TargetInvocationException)
        {
            return identifier;
        }
    }

    /// <summary>
    ///     Checks whether the API declares an identifier.
    /// </summary>
    /// <param name="path">The names of the class and of the identifier, for example <c>BuiltInCategory.OST_Walls</c>.</param>
    /// <returns><see langword="true" /> if the API declares the identifier; otherwise, <see langword="false" />.</returns>
    public bool Contains(string path)
    {
        return _catalog.Value.Find(path) is not null;
    }

    /// <summary>
    ///     Finds the object of an identifier.
    /// </summary>
    /// <param name="path">The names of the class and of the identifier.</param>
    /// <param name="document">The document of the parameter or the category.</param>
    /// <returns>The parameter without an element, the category, or the <see cref="ForgeTypeId" />.</returns>
    /// <exception cref="ContractException">No document is open, or the document has no object for the identifier.</exception>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public object GetObject(string path, Document? document)
    {
        var value = ReadValue(path);

        if (value is ForgeTypeId typeId)
        {
            return typeId;
        }

        if (document is null)
        {
            throw new ContractException(new DocumentClosedError());
        }

        try
        {
            object? documentObject = value switch
            {
                BuiltInParameter parameter => parameter.ToParameter(document),
                BuiltInCategory category => Category.GetCategory(document, category),
                _ => null
            };

            return documentObject ?? throw new ContractException(new NotFoundError { MissingPart = path });
        }
        catch (Exception exception) when (exception is Autodesk.Revit.Exceptions.ApplicationException or TargetInvocationException)
        {
            throw new ContractException(new NotFoundError { MissingPart = path });
        }
    }

    private object? ReadValue(string path)
    {
        return _catalog.Value.Find(path) switch
        {
            FieldInfo field => field.GetValue(null),
            PropertyInfo property => property.GetValue(null),
            _ => null
        };
    }

    private static string? ReadLabel(object? value, string className)
    {
        var label = value switch
        {
            BuiltInParameter parameter => LabelUtils.GetLabelFor(parameter),
            BuiltInCategory category => LabelUtils.GetLabelFor(category),
            ForgeTypeId typeId when typeId.TypeId.Length > 0 => ReadLabel(typeId, className),
            _ => null
        };

        return string.IsNullOrEmpty(label) ? null : label;
    }

    private static string? ReadLabel(ForgeTypeId typeId, string className)
    {
        return className switch
        {
            nameof(UnitTypeId) => LabelUtils.GetLabelForUnit(typeId),
            nameof(SymbolTypeId) => LabelUtils.GetLabelForSymbol(typeId),
            nameof(SpecTypeId) => LabelUtils.GetLabelForSpec(typeId),
#if REVIT2022_OR_GREATER
            nameof(ParameterTypeId) => LabelUtils.GetLabelForBuiltInParameter(typeId),
            nameof(GroupTypeId) => LabelUtils.GetLabelForGroup(typeId),
            nameof(DisciplineTypeId) => LabelUtils.GetLabelForDiscipline(typeId),
#endif
            _ => null
        };
    }
}
