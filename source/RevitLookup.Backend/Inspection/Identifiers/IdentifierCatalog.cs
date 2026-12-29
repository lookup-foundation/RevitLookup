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
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Backend.Inspection.Identifiers;

/// <summary>
///     Represents the identifiers that an assembly of the Revit API declares.
/// </summary>
/// <remarks>The catalog reads only the metadata of the assembly.</remarks>
internal sealed class IdentifierCatalog
{
    private const string EnumerationNamespace = "Autodesk.Revit.DB";
    private const string TypeIdName = "Autodesk.Revit.DB.ForgeTypeId";

    private readonly Dictionary<string, MemberInfo> _members = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="IdentifierCatalog" /> class.
    /// </summary>
    /// <param name="assembly">The assembly of the Revit API.</param>
    public IdentifierCatalog(Assembly assembly)
    {
        Classes =
        [
            ReadEnumeration(assembly, "BuiltInParameter"),
            ReadEnumeration(assembly, "BuiltInCategory"),
            ..ReadTypeIds(assembly)
        ];
    }

    /// <summary>
    ///     Gets <c>BuiltInParameter</c>, <c>BuiltInCategory</c>, and the classes with the properties of the type <c>ForgeTypeId</c>.
    /// </summary>
    public IReadOnlyList<IdentifierClass> Classes { get; }

    /// <summary>
    ///     Finds the declaration of an identifier.
    /// </summary>
    /// <param name="path">The names of the class and of the identifier, for example <c>BuiltInCategory.OST_Walls</c>.</param>
    /// <returns>The field of an enumeration, the property of the type <c>ForgeTypeId</c>, or <see langword="null" /> if the API doesn't declare the identifier.</returns>
    public MemberInfo? Find(string path)
    {
        return _members.TryGetValue(path, out var member) ? member : null;
    }

    private IdentifierClass ReadEnumeration(Assembly assembly, string name)
    {
        var enumeration = assembly.GetType($"{EnumerationNamespace}.{name}", throwOnError: true)!;
        var identifiers = new List<ApiIdentifier>();

        // Reflection doesn't guarantee the order of the fields
        foreach (var field in enumeration.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(static field => field.MetadataToken))
        {
            _members.Add($"{name}.{field.Name}", field);
            identifiers.Add(new ApiIdentifier
            {
                Name = field.Name,
                Value = Convert.ToString(field.GetRawConstantValue(), CultureInfo.InvariantCulture)
            });
        }

        return new IdentifierClass { Name = name, Identifiers = identifiers };
    }

    private IEnumerable<IdentifierClass> ReadTypeIds(Assembly assembly)
    {
        var classes = new SortedDictionary<string, List<ApiIdentifier>>(StringComparer.Ordinal);

        foreach (var type in assembly.GetExportedTypes())
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(static property => property.MetadataToken))
            {
                if (property.PropertyType.FullName != TypeIdName || property.GetIndexParameters().Length > 0)
                {
                    continue;
                }

                var path = $"{GetNestedName(type)}.{property.Name}";
                var classEnd = path.IndexOf('.');
                var className = path[..classEnd];

                if (!classes.TryGetValue(className, out var identifiers))
                {
                    classes[className] = identifiers = [];
                }

                _members.Add(path, property);
                identifiers.Add(new ApiIdentifier { Name = path[(classEnd + 1)..] });
            }
        }

        return classes.Select(static item => new IdentifierClass { Name = item.Key, Identifiers = item.Value });
    }

    /// <summary>
    ///     Returns the name of a type after the names of the types that contain it, for example <c>SpecTypeId.Boolean</c>.
    /// </summary>
    private static string GetNestedName(Type type)
    {
        return type.DeclaringType is { } declaringType ? $"{GetNestedName(declaringType)}.{type.Name}" : type.Name;
    }
}
