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
using System.Text.Json.Serialization;
using RevitLookup.Contracts.Tools;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Contains the identifiers of the Revit API with their labels.
/// </summary>
internal static partial class ApiIdentifiers
{
    private const string ParameterClass = "BuiltInParameter";
    private const string CategoryClass = "BuiltInCategory";
    private const string CategoryPrefix = "OST_";

    private static readonly Dictionary<string, Identifier[]> Classes = Load();
    private static readonly Dictionary<string, string?> TypeLabels = Classes.Where(static item => !IsEnumeration(item.Key)).SelectMany(static item => item.Value.Select(identifier => (TypeId: GetTypeIdText(item.Key, identifier.Name), identifier.Label))).DistinctBy(static item => item.TypeId).ToDictionary(static item => item.TypeId, static item => item.Label);

    /// <summary>
    ///     Selects the identifiers of a version of Revit.
    /// </summary>
    /// <param name="revitVersion">The year of Revit.</param>
    /// <returns>The classes with their identifiers.</returns>
    public static IReadOnlyList<IdentifierClass> GetClasses(int revitVersion)
    {
        return
        [
            .. Classes.Select(item => new IdentifierClass
            {
                Name = item.Key,
                Identifiers =
                [
                    .. item.Value.Where(identifier => identifier.Since <= revitVersion && identifier.Until >= revitVersion).Select(identifier => new ApiIdentifier
                    {
                        Name = identifier.Name,
                        Value = identifier.Value is { } value ? $"{value}" : GetTypeIdText(item.Key, identifier.Name) + "-1.0.0",
                        Label = item.Key == CategoryClass ? FindLabel((BuiltInCategory)identifier.Value!) : identifier.Label
                    })
                ]
            }).Where(static identifierClass => identifierClass.Identifiers.Count > 0)
        ];
    }

    /// <summary>
    ///     Selects the identifiers of the units, the symbols, the groups, or the disciplines.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <returns>The identifiers.</returns>
    public static IList<ForgeTypeId> GetTypeIds(string className)
    {
        return [.. Classes[className].Select(identifier => new ForgeTypeId($"{GetTypeIdText(className, identifier.Name)}-1.0.0"))];
    }

    /// <summary>
    ///     Returns the label of an identifier.
    /// </summary>
    /// <param name="typeId">The identifier. The version after the name doesn't change the label.</param>
    /// <returns>The label.</returns>
    /// <exception cref="Autodesk.Revit.Exceptions.ArgumentException">No class contains the identifier.</exception>
    public static string GetLabel(ForgeTypeId typeId)
    {
        return TypeLabels.GetValueOrDefault(typeId.TypeId.Split('-')[0]) ?? throw new Autodesk.Revit.Exceptions.ArgumentException("The identifier has no label.");
    }

    /// <summary>
    ///     Returns the label of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The label.</returns>
    /// <exception cref="Autodesk.Revit.Exceptions.ArgumentException">Revit has no label for the parameter.</exception>
    public static string GetLabel(BuiltInParameter parameter)
    {
        return Array.Find(Classes[ParameterClass], identifier => identifier.Value == (long)parameter)?.Label ?? throw new Autodesk.Revit.Exceptions.ArgumentException("The parameter has no label.");
    }

    /// <summary>
    ///     Finds the label of a category.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <returns>The label, or <see langword="null" /> if Revit shows no category with the identifier.</returns>
    /// <remarks>The documentation of the Revit API doesn't contain the labels of the categories, therefore the words of the name replace them.</remarks>
    public static string? FindLabel(BuiltInCategory category)
    {
        if (SampleCategory.All.FirstOrDefault(sampleCategory => sampleCategory.Identifier == category) is { Name: var label })
        {
            return label;
        }

        return Array.Find(Classes[CategoryClass], identifier => identifier.Value == (long)category)?.Name is { } name
               && name.StartsWith(CategoryPrefix, StringComparison.Ordinal)
               && !name.Contains("Obsolete", StringComparison.OrdinalIgnoreCase)
               && !name.Contains("Deprecated", StringComparison.OrdinalIgnoreCase)
            ? PostableCommands.SeparateWords(name[CategoryPrefix.Length..].Replace('_', ' '))
            : null;
    }

    private static bool IsEnumeration(string className)
    {
        return className is ParameterClass or CategoryClass;
    }

    private static string GetTypeIdText(string className, string path)
    {
        var name = path.Split('.')[^1];
        var schema = className switch
        {
            "UnitTypeId" => "autodesk.unit.unit",
            "SymbolTypeId" => "autodesk.unit.symbol",
            "SpecTypeId" => "autodesk.spec.aec",
            "GroupTypeId" => "autodesk.parameter.group",
            "DisciplineTypeId" => "autodesk.spec.discipline",
            _ => "autodesk.revit.parameter"
        };

        return $"{schema}:{char.ToLowerInvariant(name[0])}{name[1..]}";
    }

    private static Dictionary<string, Identifier[]> Load()
    {
        using var stream = typeof(ApiIdentifiers).Assembly.GetManifestResourceStream("RevitIdentifiers.json")!;

        return JsonSerializer.Deserialize(stream, IdentifierJsonContext.Default.DictionaryStringIdentifierArray)!;
    }

    /// <summary>
    ///     Represents an identifier with the versions of Revit that contain it.
    /// </summary>
    /// <param name="Name">The path in the class.</param>
    /// <param name="Value">The number of a parameter or a category.</param>
    /// <param name="Label">The text in the user interface of Revit.</param>
    /// <param name="Since">The first version of Revit.</param>
    /// <param name="Until">The last version of Revit.</param>
    private sealed record Identifier(string Name, long? Value, string? Label, int Since = 0, int Until = int.MaxValue);

    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(Dictionary<string, Identifier[]>))]
    private sealed partial class IdentifierJsonContext : JsonSerializerContext;
}
