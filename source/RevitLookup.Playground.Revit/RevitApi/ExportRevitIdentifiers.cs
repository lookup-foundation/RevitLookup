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

// Writes RevitIdentifiers.json from the packages of the Revit API that a build of every version of Revit downloads:
// dotnet run source/RevitLookup.Playground.Revit/RevitApi/ExportRevitIdentifiers.cs

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

const int firstVersion = 2021;
const int lastVersion = 2027;
const string packageName = "nice3point.revit.api.revitapi";

var classes = new[] { "BuiltInParameter", "BuiltInCategory", "DisciplineTypeId", "GroupTypeId", "ParameterTypeId", "SpecTypeId", "SymbolTypeId", "UnitTypeId" }.ToDictionary(static name => name, static _ => new Dictionary<string, ExportedIdentifier>());

for (var version = firstVersion; version <= lastVersion; version++)
{
    using var assembly = new PEReader(File.OpenRead(FindFile(version, "RevitAPI.dll")));
    var reader = assembly.GetMetadataReader();
    var labels = new IdentifierLabels(FindFile(version, "RevitAPI.xml"));

    foreach (var definition in reader.TypeDefinitions.Select(reader.GetTypeDefinition))
    {
        // The specifications of the texts and the references are in nested classes of SpecTypeId
        var declaringType = definition.GetDeclaringType();
        var owner = declaringType.IsNil ? definition : reader.GetTypeDefinition(declaringType);
        var className = reader.GetString(owner.Name);
        if (reader.GetString(owner.Namespace) != "Autodesk.Revit.DB" || !classes.TryGetValue(className, out var identifiers))
        {
            continue;
        }

        var prefix = declaringType.IsNil ? string.Empty : $"{reader.GetString(definition.Name)}.";
        foreach (var (name, value) in ReadIdentifiers(reader, definition))
        {
            var since = identifiers.TryGetValue(prefix + name, out var known) ? known.Since : version;
            identifiers[prefix + name] = new ExportedIdentifier(value, labels.Find(className, prefix + name), since, version);
        }
    }
}

var path = Path.Combine(GetScriptDirectory(), "RevitIdentifiers.json");
File.WriteAllText(path, Write(classes));
Console.WriteLine($"{path}: {classes.Values.Sum(static identifiers => identifiers.Count)} identifiers");

string FindFile(int version, string fileName)
{
    var packagesDirectory = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
    var packageDirectory = Path.Combine(packagesDirectory, packageName);
    var latest = Directory.Exists(packageDirectory)
        ? Directory.GetDirectories(packageDirectory, $"{version}.*").MaxBy(static directory => Version.Parse(Path.GetFileName(directory)))
        : null;

    return latest is null
        ? throw new InvalidOperationException($"The package {packageName} for Revit {version} isn't downloaded. Build the solution for Revit {version}.")
        : Directory.GetFiles(latest, fileName, SearchOption.AllDirectories).Single();
}

static string GetScriptDirectory([CallerFilePath] string scriptPath = "")
{
    return Path.GetDirectoryName(scriptPath)!;
}

static IEnumerable<(string Name, object? Value)> ReadIdentifiers(MetadataReader reader, TypeDefinition definition)
{
    foreach (var field in definition.GetFields().Select(reader.GetFieldDefinition).Where(static field => field.Attributes.HasFlag(FieldAttributes.Literal)))
    {
        var constant = reader.GetConstant(field.GetDefaultValue());
        yield return (reader.GetString(field.Name), reader.GetBlobReader(constant.Value).ReadConstant(constant.TypeCode));
    }

    foreach (var property in definition.GetProperties().Select(reader.GetPropertyDefinition).Where(property => reader.GetMethodDefinition(property.GetAccessors().Getter).Attributes.HasFlag(MethodAttributes.Static | MethodAttributes.Public)))
    {
        yield return (reader.GetString(property.Name), null);
    }
}

static string Write(Dictionary<string, Dictionary<string, ExportedIdentifier>> classes)
{
    return $"{{\n{string.Join(",\n", classes.Select(static type => $"  \"{type.Key}\": [\n{string.Join(",\n", type.Value.Select(static identifier => $"    {{ {WriteIdentifier(identifier.Key, identifier.Value)} }}"))}\n  ]"))}\n}}\n";
}

static string WriteIdentifier(string name, ExportedIdentifier identifier)
{
    string?[] fields =
    [
        $"\"name\": \"{name}\"",
        identifier.Value is null ? null : $"\"value\": {identifier.Value}",
        identifier.Label is null ? null : $"\"label\": \"{JsonEncodedText.Encode(identifier.Label, JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\"",
        identifier.Since == firstVersion ? null : $"\"since\": {identifier.Since}",
        identifier.Until == lastVersion ? null : $"\"until\": {identifier.Until}"
    ];

    return string.Join(", ", fields.OfType<string>());
}

/// <summary>
///     Represents an identifier with the versions of Revit that contain it.
/// </summary>
internal sealed record ExportedIdentifier(object? Value, string? Label, int Since, int Until);

/// <summary>
///     Reads the English labels of the identifiers from the documentation of the Revit API.
/// </summary>
/// <remarks>The documentation doesn't contain the labels of <c>BuiltInCategory</c>.</remarks>
internal sealed partial class IdentifierLabels(string path)
{
    private readonly Dictionary<string, string> _summaries = XDocument.Load(path)
        .Descendants("member")
        .DistinctBy(static member => member.Attribute("name")!.Value[2..])
        .ToDictionary(static member => member.Attribute("name")!.Value[2..], static member => member.Element("summary")?.Value.Trim() ?? "");

    public string? Find(string className, string name)
    {
        if (!_summaries.TryGetValue($"Autodesk.Revit.DB.{className}.{name}", out var summary))
        {
            return null;
        }

        return className switch
        {
            "BuiltInParameter" or "ParameterTypeId" => ParameterLabel.Match(summary) is { Success: true } match ? match.Groups[1].Value : null,
            "SymbolTypeId" => RepairEncoding(SymbolLabel.Match(summary).Groups[1].Value),
            _ => RepairEncoding(char.ToUpperInvariant(summary[0]) + summary[1..].Split(", in discipline")[0].TrimEnd('.'))
        };
    }

    [GeneratedRegex("^\"([^\"]*)\"")]
    private static partial Regex ParameterLabel { get; }

    [GeneratedRegex("^Symbol (.+?), indicating")]
    private static partial Regex SymbolLabel { get; }

    /// <summary>
    ///     Repairs a text in UTF-8 that the documentation contains in the encoding of Windows.
    /// </summary>
    private static string RepairEncoding(string text)
    {
        return text.All(char.IsAscii) ? text : Encoding.UTF8.GetString(CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetBytes(text));
    }
}
