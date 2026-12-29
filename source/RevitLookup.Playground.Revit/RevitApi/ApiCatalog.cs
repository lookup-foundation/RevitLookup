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

using System.Text.Json;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Playground.Revit.RevitApi;

/// <summary>
///     Represents the types of the Revit API in one version of Revit.
/// </summary>
internal sealed class ApiCatalog
{
    private const string EnumerationType = "System.Enum";

    private static readonly Lazy<ApiType[]> AllTypes = new(ReadTypes);

    private readonly Dictionary<string, ApiType> _types;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ApiCatalog" /> class.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    public ApiCatalog(int revitVersion)
    {
        _types = AllTypes.Value
            .Select(type => type with { Members = type.Members.Where(member => member.IsAvailable(revitVersion)).ToArray() })
            .Where(type => type.Members.Count > 0)
            .ToDictionary(type => type.Name);
    }

    /// <summary>
    ///     Determines whether the catalog describes the specified class.
    /// </summary>
    /// <param name="typeName">The full name of the type.</param>
    /// <returns><see langword="true" /> if the type is a class of the catalog; otherwise, <see langword="false" />.</returns>
    public bool HasClass(string typeName)
    {
        return _types.TryGetValue(typeName, out var type) && type.BaseType != EnumerationType;
    }

    /// <summary>
    ///     Finds a class and its base classes.
    /// </summary>
    /// <param name="typeName">The full name of the class.</param>
    /// <returns>The classes from the nearest one, or an empty sequence if the version of Revit doesn't have the class.</returns>
    public IEnumerable<ApiType> GetHierarchy(string typeName)
    {
        for (var type = _types.GetValueOrDefault(typeName); type is not null; type = type.BaseType is null ? null : _types.GetValueOrDefault(type.BaseType))
        {
            yield return type;
        }
    }

    /// <summary>
    ///     Finds the names of the values of an enumeration.
    /// </summary>
    /// <param name="typeName">The full name of the type.</param>
    /// <returns>The names, or <see langword="null" /> if the type isn't an enumeration of the catalog.</returns>
    public IReadOnlyList<string>? GetEnumerationNames(string typeName)
    {
        return _types.TryGetValue(typeName, out var type) && type.BaseType == EnumerationType ? type.Members.Select(member => member.Name).ToArray() : null;
    }

    /// <summary>
    ///     Finds the classes whose static properties return an identifier.
    /// </summary>
    /// <returns>The classes in the order of their names.</returns>
    public IEnumerable<ApiType> FindTypeIdClasses()
    {
        return _types.Values.Where(static type => type.Members.Any(static member => member is { Kind: MemberKind.Property, IsStatic: true, ReturnType: "Autodesk.Revit.DB.ForgeTypeId" })).OrderBy(static type => type.Name, StringComparer.Ordinal);
    }

    /// <summary>
    ///     Returns the values of an enumeration.
    /// </summary>
    /// <param name="typeName">The full name of the enumeration.</param>
    /// <returns>The values in the order of their declaration.</returns>
    public IReadOnlyList<ApiMember> GetEnumerationValues(string typeName)
    {
        return _types[typeName].Members;
    }

    private static ApiType[] ReadTypes()
    {
        using var stream = typeof(ApiCatalog).Assembly.GetManifestResourceStream("RevitApi.json")!;

        return JsonSerializer.Deserialize(stream, ApiJsonContext.Default.ApiTypeArray)!;
    }
}
