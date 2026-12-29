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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.RevitApi;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Represents the identifiers of the Revit API in one version of Revit.
/// </summary>
internal sealed class SampleIdentifiers
{
    private const string ParameterClass = "BuiltInParameter";
    private const string CategoryClass = "BuiltInCategory";
    private const string CategoryPrefix = "OST_";
    private const string ApiNamespace = "Autodesk.Revit.DB.";

    private readonly Dictionary<string, ApiIdentifier> _identifiers;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleIdentifiers" /> class.
    /// </summary>
    /// <param name="catalog">The Revit API of the version.</param>
    public SampleIdentifiers(ApiCatalog catalog)
    {
        Classes =
        [
            new IdentifierClass { Name = ParameterClass, Identifiers = [.. catalog.GetEnumerationValues(ApiNamespace + ParameterClass).Select(static value => new ApiIdentifier { Name = value.Name, Value = value.Value, Label = value.Label })] },
            new IdentifierClass { Name = CategoryClass, Identifiers = [.. catalog.GetEnumerationValues(ApiNamespace + CategoryClass).Select(static value => new ApiIdentifier { Name = value.Name, Value = value.Value, Label = CreateCategoryLabel(value.Name) })] },
            .. catalog.FindTypeIdClasses().GroupBy(static type => type.Name[ApiNamespace.Length..].Split('+')[0], CreateTypeIds)
        ];

        Names = [.. Classes.Select(static identifierClass => identifierClass with { Identifiers = [.. identifierClass.Identifiers.Select(identifier => identifier with { Value = IsEnumeration(identifierClass.Name) ? identifier.Value : null, Label = null })] })];

        _identifiers = Classes.SelectMany(static identifierClass => identifierClass.Identifiers.Select(identifier => (Path: $"{identifierClass.Name}.{identifier.Name}", Identifier: identifier))).ToDictionary(static item => item.Path, static item => item.Identifier);
    }

    /// <summary>
    ///     Gets the classes whose identifiers have the labels and the values that Revit returns.
    /// </summary>
    /// <remarks>Revit refuses the labels of the obsolete categories and of <c>INVALID</c>.</remarks>
    public IReadOnlyList<IdentifierClass> Classes { get; }

    /// <summary>
    ///     Gets the classes with the names and the numbers that the API declares.
    /// </summary>
    public IReadOnlyList<IdentifierClass> Names { get; }

    /// <summary>
    ///     Finds the object of an identifier.
    /// </summary>
    /// <param name="path">The names of the class and of the identifier, for example <c>BuiltInCategory.OST_Walls</c>.</param>
    /// <param name="document">The active document, or <see langword="null" /> if no document is open.</param>
    /// <returns>The object, or <see langword="null" /> if the API has no such identifier.</returns>
    /// <exception cref="ContractException">No document is open, or the document has no object for the identifier.</exception>
    public SampleObject? Find(string path, SampleDocument? document)
    {
        if (!_identifiers.TryGetValue(path, out var identifier))
        {
            return null;
        }

        var className = path.Split('.')[0];

        if (!IsEnumeration(className))
        {
            return CreateTypeId(path, identifier);
        }

        if (document is null)
        {
            throw new ContractException(new DocumentClosedError());
        }

        return identifier.Label is not { } label ? throw new ContractException(new NotFoundError { MissingPart = path })
            : className == ParameterClass ? CreateParameter(path, identifier.Name, label)
            : (SampleCategory.All.FirstOrDefault(category => category.BuiltInCategory == identifier.Name) ?? new SampleCategory(label, identifier.Name, ElementClass: "", ElementCount: 0)).CreateObject(document, path);
    }

    private static bool IsEnumeration(string className)
    {
        return className is ParameterClass or CategoryClass;
    }

    private static string? CreateCategoryLabel(string name)
    {
        if (!name.StartsWith(CategoryPrefix, StringComparison.Ordinal) || name.Contains("Obsolete", StringComparison.OrdinalIgnoreCase) || name.Contains("Deprecated", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return SampleCategory.All.FirstOrDefault(category => category.BuiltInCategory == name)?.Name ?? SampleCommands.SeparateWords(name[CategoryPrefix.Length..].Replace('_', ' '));
    }

    private static IdentifierClass CreateTypeIds(string className, IEnumerable<ApiType> types)
    {
        return new IdentifierClass
        {
            Name = className,
            Identifiers =
            [
                .. types.SelectMany(type => type.Members.Select(member => new ApiIdentifier
                {
                    Name = $"{type.Name[(ApiNamespace.Length + className.Length)..].Replace('+', '.')}.{member.Name}"[1..],
                    Value = CreateTypeIdText(className, member.Name),
                    Label = member.Label
                }))
            ]
        };
    }

    /// <summary>
    ///     Creates the text of a type ID in the format of Autodesk Forge.
    /// </summary>
    /// <remarks>Only a running Revit returns the original texts.</remarks>
    private static string CreateTypeIdText(string className, string name)
    {
        var schema = className switch
        {
            "UnitTypeId" => "autodesk.unit.unit",
            "SymbolTypeId" => "autodesk.unit.symbol",
            "SpecTypeId" => "autodesk.spec.aec",
            "GroupTypeId" => "autodesk.parameter.group",
            "DisciplineTypeId" => "autodesk.spec.discipline",
            _ => "autodesk.revit.parameter"
        };

        return $"{schema}:{char.ToLowerInvariant(name[0])}{name[1..]}-1.0.0";
    }

    private static SampleObject CreateTypeId(string path, ApiIdentifier identifier)
    {
        return new SampleObject("Autodesk.Revit.DB.ForgeTypeId", identifier.Name)
        {
            Key = path,
            Description = identifier.Value,
            Values = memberName => memberName switch
            {
                "TypeId" => identifier.Value!,
                "IsValidObject" => true,
                "Empty" => false,
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates a parameter that belongs to no element.
    /// </summary>
    private static SampleObject CreateParameter(string path, string name, string label)
    {
        return new SampleObject("Autodesk.Revit.DB.Parameter", label)
        {
            Key = path,
            Values = memberName => memberName switch
            {
                "Id" => name,
                "Definition" => new SampleObject("Autodesk.Revit.DB.InternalDefinition", label)
                {
                    Values = definitionMember => definitionMember switch
                    {
                        "Name" => label,
                        "BuiltInParameter" => Enumeration(name),
                        "Visible" or "InternalVisible" => true,
                        "Id" => InvalidElementId,
                        _ => null
                    }
                },
                "Element" => NullObject,
                "AsString" or "AsValueString" => NullText,
                "AsDouble" or "AsInteger" => 0,
                "AsElementId" => InvalidElementId,
                "HasValue" or "IsShared" or "IsReadOnly" or "UserModifiable" => false,
                "GUID" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "This parameter is not a shared parameter."),
                _ => null
            }
        };
    }
}
