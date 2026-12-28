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

// Writes RevitApi.json from the packages of the Revit API that a build of every version of Revit downloads:
// dotnet run source/RevitLookup.Playground/RevitApi/ExportRevitApi.cs

using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

const int firstVersion = 2021;
const int lastVersion = 2027;

string[] packageNames = ["nice3point.revit.api.revitapi", "nice3point.revit.api.revitapiui", "nice3point.revit.api.adwindows"];

// The base classes of these types and the enumerations of their members follow automatically
string[] typeNames =
[
    "Autodesk.Revit.ApplicationServices.Application",
    "Autodesk.Revit.DB.Architecture.Room",
    "Autodesk.Revit.DB.BoundarySegment",
    "Autodesk.Revit.DB.BoundingBoxXYZ",
    "Autodesk.Revit.DB.Category",
    "Autodesk.Revit.DB.Color",
    "Autodesk.Revit.DB.CompoundStructure",
    "Autodesk.Revit.DB.CompoundStructureLayer",
    "Autodesk.Revit.DB.CurtainGrid",
    "Autodesk.Revit.DB.Document",
    "Autodesk.Revit.DB.Edge",
    "Autodesk.Revit.DB.ElementId",
    "Autodesk.Revit.DB.EvaluatedParameter",
    "Autodesk.Revit.DB.Events.DocumentChangedEventArgs",
    "Autodesk.Revit.DB.Events.DocumentClosedEventArgs",
    "Autodesk.Revit.DB.Events.DocumentOpenedEventArgs",
    "Autodesk.Revit.DB.Events.DocumentSavedEventArgs",
    "Autodesk.Revit.DB.Events.DocumentSavingEventArgs",
    "Autodesk.Revit.DB.Events.FailuresProcessingEventArgs",
    "Autodesk.Revit.DB.Events.FileExportedEventArgs",
    "Autodesk.Revit.DB.Events.FileExportingEventArgs",
    "Autodesk.Revit.DB.ExtensibleStorage.Field",
    "Autodesk.Revit.DB.ExtensibleStorage.Schema",
    "Autodesk.Revit.DB.ExternalService.ExternalService",
    "Autodesk.Revit.DB.FailureMessage",
    "Autodesk.Revit.DB.Family",
    "Autodesk.Revit.DB.FamilyInstance",
    "Autodesk.Revit.DB.FamilySymbol",
    "Autodesk.Revit.DB.Floor",
    "Autodesk.Revit.DB.FloorType",
    "Autodesk.Revit.DB.ForgeTypeId",
    "Autodesk.Revit.DB.GeometryElement",
    "Autodesk.Revit.DB.Grid",
    "Autodesk.Revit.DB.InternalDefinition",
    "Autodesk.Revit.DB.Level",
    "Autodesk.Revit.DB.Line",
    "Autodesk.Revit.DB.LocationCurve",
    "Autodesk.Revit.DB.LocationPoint",
    "Autodesk.Revit.DB.Material",
    "Autodesk.Revit.DB.Mechanical.Duct",
    "Autodesk.Revit.DB.Mechanical.DuctType",
    "Autodesk.Revit.DB.Panel",
    "Autodesk.Revit.DB.PanelType",
    "Autodesk.Revit.DB.Parameter",
    "Autodesk.Revit.DB.PerformanceAdviser",
    "Autodesk.Revit.DB.PerformanceAdviserRuleId",
    "Autodesk.Revit.DB.Phase",
    "Autodesk.Revit.DB.PlanarFace",
    "Autodesk.Revit.DB.ProjectInfo",
    "Autodesk.Revit.DB.Reference",
    "Autodesk.Revit.DB.RevitLinkInstance",
    "Autodesk.Revit.DB.RevitLinkType",
    "Autodesk.Revit.DB.Solid",
    "Autodesk.Revit.DB.Subelement",
    "Autodesk.Revit.DB.Transform",
    "Autodesk.Revit.DB.UpdaterInfo",
    "Autodesk.Revit.DB.ViewPlan",
    "Autodesk.Revit.DB.ViewSchedule",
    "Autodesk.Revit.DB.ViewSheet",
    "Autodesk.Revit.DB.Wall",
    "Autodesk.Revit.DB.WallType",
    "Autodesk.Revit.DB.XYZ",
    "Autodesk.Revit.UI.Events.IdlingEventArgs",
    "Autodesk.Revit.UI.Events.SelectionChangedEventArgs",
    "Autodesk.Revit.UI.Events.ViewActivatedEventArgs",
    "Autodesk.Revit.UI.PostableCommand",
    "Autodesk.Revit.UI.RevitCommandId",
    "Autodesk.Revit.UI.UIApplication",
    "Autodesk.Revit.UI.UIControlledApplication",
    "Autodesk.Revit.UI.UIDocument",
    "Autodesk.Windows.ComponentManager",
    "Autodesk.Windows.RibbonButton",
    "Autodesk.Windows.RibbonControl",
    "Autodesk.Windows.RibbonPanel",
    "Autodesk.Windows.RibbonPanelSource",
    "Autodesk.Windows.RibbonTab",
    "Autodesk.Windows.RibbonToolTip"
];

var packagesDirectory = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
var types = new SortedDictionary<string, ExportedType>(StringComparer.Ordinal);

for (var version = firstVersion; version <= lastVersion; version++)
{
    using var api = new RevitApiMetadata(packageNames.Select(packageName => FindFile(packageName, version, "*.dll")), new IdentifierLabels(FindFile(packageNames[0], version, "RevitAPI.xml")));

    var pendingNames = new Queue<string>([.. typeNames, .. api.FindIdentifierClasses()]);
    var visitedNames = new HashSet<string>();
    while (pendingNames.TryDequeue(out var name))
    {
        if (!visitedNames.Add(name) || api.ReadType(name) is not { } type)
        {
            continue;
        }

        if (!types.TryGetValue(name, out var exportedType))
        {
            types[name] = exportedType = new ExportedType();
        }

        exportedType.Add(version, type);

        if (type.BaseType is not null)
        {
            pendingNames.Enqueue(type.BaseType);
        }

        foreach (var typeName in type.Members.SelectMany(member => member.ReferencedTypes).Where(api.IsEnumeration))
        {
            pendingNames.Enqueue(typeName);
        }
    }
}

var path = Path.Combine(GetScriptDirectory(), "RevitApi.json");
File.WriteAllText(path, Write(types));
Console.WriteLine($"{path}: {types.Count} types");

string FindFile(string packageName, int version, string pattern)
{
    var packageDirectory = Path.Combine(packagesDirectory, packageName);
    var latest = Directory.Exists(packageDirectory)
        ? Directory.GetDirectories(packageDirectory, $"{version}.*").MaxBy(directory => Version.Parse(Path.GetFileName(directory)))
        : null;

    return latest is null
        ? throw new InvalidOperationException($"The package {packageName} for Revit {version} isn't downloaded. Build the solution for Revit {version}.")
        : Directory.GetFiles(latest, pattern, SearchOption.AllDirectories).Single();
}

static string GetScriptDirectory([CallerFilePath] string scriptPath = "")
{
    return Path.GetDirectoryName(scriptPath)!;
}

static string Write(IReadOnlyDictionary<string, ExportedType> types)
{
    var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    var json = new StringBuilder("[");
    foreach (var (typeIndex, (name, type)) in types.Index())
    {
        json.Append(typeIndex == 0 ? "\n" : ",\n").Append("  {\n    \"name\": \"").Append(name).Append("\",\n");
        if (type.BaseType is not null)
        {
            json.Append("    \"baseType\": \"").Append(type.BaseType).Append("\",\n");
        }

        json.Append("    \"members\": [");
        foreach (var (memberIndex, member) in type.GetMembers(firstVersion, lastVersion).Index())
        {
            json.Append(memberIndex == 0 ? "\n      " : ",\n      ").Append(member.ToJsonString(options));
        }

        json.Append("\n    ]\n  }");
    }

    return json.Append("\n]\n").ToString();
}

/// <summary>
///     Represents a type with the members of every version of Revit.
/// </summary>
internal sealed class ExportedType
{
    private readonly Dictionary<string, (ApiMember Member, int Since, int Until)> _members = [];

    public string? BaseType { get; private set; }

    public void Add(int version, ApiType type)
    {
        BaseType = type.BaseType;
        foreach (var member in type.Members)
        {
            var since = _members.TryGetValue(member.Signature, out var known) ? known.Since : version;
            _members[member.Signature] = (member, since, version);
        }
    }

    public IEnumerable<JsonObject> GetMembers(int firstVersion, int lastVersion)
    {
        foreach (var (member, since, until) in _members.Values)
        {
            var json = member.ToJson();
            if (since != firstVersion)
            {
                json["since"] = since;
            }

            if (until != lastVersion)
            {
                json["until"] = until;
            }

            yield return json;
        }
    }
}

internal sealed record ApiType(string? BaseType, IReadOnlyList<ApiMember> Members);

internal sealed record ApiParameter(string Name, string Type, string? DefaultValue);

internal sealed record ApiMember(string Kind, string Name, string? ReturnType, bool CanWrite, bool IsStatic, bool IsPrivate, IReadOnlyList<ApiParameter> Parameters)
{
    public string? Value { get; init; }

    public string? Label { get; init; }

    public string Signature => $"{(IsPrivate ? "private " : string.Empty)}{Kind} {ReturnType} {Name}({string.Join(", ", Parameters.Select(parameter => parameter.Type))})";

    public IEnumerable<string> ReferencedTypes => ReturnType is null ? [] : Parameters.Select(parameter => parameter.Type).Append(ReturnType);

    public JsonObject ToJson()
    {
        var json = new JsonObject { ["kind"] = Kind, ["name"] = Name };
        if (ReturnType is not null)
        {
            json["returnType"] = ReturnType;
        }

        if (Value is not null)
        {
            json["value"] = Value;
        }

        if (Label is not null)
        {
            json["label"] = Label;
        }

        if (CanWrite)
        {
            json["canWrite"] = true;
        }

        if (IsStatic)
        {
            json["isStatic"] = true;
        }

        if (IsPrivate)
        {
            json["isPrivate"] = true;
        }

        if (Parameters.Count > 0)
        {
            json["parameters"] = new JsonArray(Parameters.Select(JsonNode (parameter) =>
            {
                var parameterJson = new JsonObject { ["name"] = parameter.Name, ["type"] = parameter.Type };
                if (parameter.DefaultValue is not null)
                {
                    parameterJson["defaultValue"] = parameter.DefaultValue;
                }

                return parameterJson;
            }).ToArray());
        }

        return json;
    }
}

/// <summary>
///     Reads the English labels of the identifiers from the documentation of the Revit API.
/// </summary>
/// <remarks>The documentation doesn't contain the labels of <c>BuiltInCategory</c>.</remarks>
internal sealed partial class IdentifierLabels(string path)
{
    private readonly Dictionary<string, string> _summaries = XDocument.Load(path)
        .Descendants("member")
        .DistinctBy(static member => member.Attribute("name")!.Value[2..])
        .ToDictionary(static member => member.Attribute("name")!.Value[2..].Replace("SpecTypeId.", "SpecTypeId+"), static member => member.Element("summary")?.Value.Trim() ?? "");

    public string? Find(string typeName, string name)
    {
        var separator = typeName.EndsWith("SpecTypeId", StringComparison.Ordinal) ? '+' : '.';
        if (!_summaries.TryGetValue($"{typeName}{separator}{name}", out var summary))
        {
            return null;
        }

        return typeName.Split('.')[^1] switch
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

/// <summary>
///     Reads the types of the assemblies of one version of Revit from their metadata.
/// </summary>
internal sealed class RevitApiMetadata : IDisposable
{
    private const string TypeIdName = "Autodesk.Revit.DB.ForgeTypeId";

    private static readonly string[] IdentifierEnumerations = ["Autodesk.Revit.DB.BuiltInCategory", "Autodesk.Revit.DB.BuiltInParameter"];

    private readonly List<PEReader> _assemblies = [];
    private readonly IdentifierLabels _labels;
    private readonly Dictionary<string, (MetadataReader Reader, TypeDefinition Definition)> _types = [];

    public RevitApiMetadata(IEnumerable<string> paths, IdentifierLabels labels)
    {
        _labels = labels;

        foreach (var path in paths)
        {
            var assembly = new PEReader(File.OpenRead(path));
            _assemblies.Add(assembly);

            var reader = assembly.GetMetadataReader();
            foreach (var handle in reader.TypeDefinitions)
            {
                var definition = reader.GetTypeDefinition(handle);
                if ((definition.Attributes & TypeAttributes.VisibilityMask) is TypeAttributes.Public or TypeAttributes.NestedPublic)
                {
                    _types[TypeNameProvider.Instance.GetTypeFromDefinition(reader, handle, rawTypeKind: 0)] = (reader, definition);
                }
            }
        }
    }

    public void Dispose()
    {
        _assemblies.ForEach(static assembly => assembly.Dispose());
    }

    public bool IsEnumeration(string name)
    {
        return _types.TryGetValue(name, out var type) && GetBaseType(type.Reader, type.Definition) == "System.Enum";
    }

    public IEnumerable<string> FindIdentifierClasses()
    {
        return _types.Where(static type => ReadProperties(type.Value.Reader, type.Value.Definition).Any(IsIdentifier)).Select(static type => type.Key);
    }

    public ApiType? ReadType(string name)
    {
        if (!_types.TryGetValue(name, out var type))
        {
            return null;
        }

        var (reader, definition) = type;
        var baseType = GetBaseType(reader, definition);

        if (baseType == "System.Enum")
        {
            return new ApiType(baseType, ReadValues(reader, definition).Select(value => IdentifierEnumerations.Contains(name) ? value with { Label = _labels.Find(name, value.Name) } : value with { Value = null }).ToArray());
        }

        var identifiers = ReadProperties(reader, definition).Where(IsIdentifier).Select(property => property with { Label = _labels.Find(name, property.Name) }).ToArray();

        return identifiers.Length > 0
            ? new ApiType(BaseType: null, identifiers)
            : new ApiType(baseType is not null && _types.ContainsKey(baseType) ? baseType : null, [.. ReadFields(reader, definition), .. ReadProperties(reader, definition), .. ReadMethods(reader, definition), .. ReadEvents(reader, definition)]);
    }

    private static string? GetBaseType(MetadataReader reader, TypeDefinition definition)
    {
        return definition.BaseType.Kind switch
        {
            _ when definition.BaseType.IsNil => null,
            HandleKind.TypeReference => TypeNameProvider.Instance.GetTypeFromReference(reader, (TypeReferenceHandle)definition.BaseType, rawTypeKind: 0),
            HandleKind.TypeDefinition => TypeNameProvider.Instance.GetTypeFromDefinition(reader, (TypeDefinitionHandle)definition.BaseType, rawTypeKind: 0),
            _ => null
        };
    }

    private static IEnumerable<ApiMember> ReadValues(MetadataReader reader, TypeDefinition definition)
    {
        return definition.GetFields()
            .Select(reader.GetFieldDefinition)
            .Where(static field => field.Attributes.HasFlag(FieldAttributes.Literal))
            .Select(field => new ApiMember("field", reader.GetString(field.Name), ReturnType: null, CanWrite: false, IsStatic: false, IsPrivate: false, []) { Value = ReadConstant(reader, reader.GetConstant(field.GetDefaultValue())) });
    }

    private static bool IsIdentifier(ApiMember member)
    {
        return member is { IsStatic: true, IsPrivate: false, ReturnType: TypeIdName };
    }

    private static IEnumerable<ApiMember> ReadFields(MetadataReader reader, TypeDefinition definition)
    {
        return definition.GetFields()
            .Select(reader.GetFieldDefinition)
            .Where(field => IsReadable(reader.GetString(field.Name)))
            .Select(field => new ApiMember("field", reader.GetString(field.Name), field.DecodeSignature(TypeNameProvider.Instance, genericContext: null), CanWrite: false, field.Attributes.HasFlag(FieldAttributes.Static), (field.Attributes & FieldAttributes.FieldAccessMask) is not FieldAttributes.Public, []));
    }

    private static IEnumerable<ApiMember> ReadProperties(MetadataReader reader, TypeDefinition definition)
    {
        foreach (var property in definition.GetProperties().Select(reader.GetPropertyDefinition))
        {
            var accessors = property.GetAccessors();
            if (accessors.Getter.IsNil)
            {
                continue;
            }

            var getter = reader.GetMethodDefinition(accessors.Getter);
            var signature = getter.DecodeSignature(TypeNameProvider.Instance, genericContext: null);
            var canWrite = !accessors.Setter.IsNil && IsPublic(reader.GetMethodDefinition(accessors.Setter));

            yield return new ApiMember("property", reader.GetString(property.Name), signature.ReturnType, canWrite, getter.Attributes.HasFlag(MethodAttributes.Static), !IsPublic(getter), ReadParameters(reader, getter, signature));
        }
    }

    private static IEnumerable<ApiMember> ReadMethods(MetadataReader reader, TypeDefinition definition)
    {
        foreach (var method in definition.GetMethods().Select(reader.GetMethodDefinition).Where(static method => method.GetGenericParameters().Count == 0))
        {
            var name = reader.GetString(method.Name);
            if (method.Attributes.HasFlag(MethodAttributes.SpecialName) || !IsReadable(name))
            {
                continue;
            }

            var signature = method.DecodeSignature(TypeNameProvider.Instance, genericContext: null);
            yield return new ApiMember("method", name, signature.ReturnType, CanWrite: false, method.Attributes.HasFlag(MethodAttributes.Static), !IsPublic(method), ReadParameters(reader, method, signature));
        }
    }

    private static IEnumerable<ApiMember> ReadEvents(MetadataReader reader, TypeDefinition definition)
    {
        foreach (var eventDefinition in definition.GetEvents().Select(reader.GetEventDefinition))
        {
            var adder = reader.GetMethodDefinition(eventDefinition.GetAccessors().Adder);
            var signature = adder.DecodeSignature(TypeNameProvider.Instance, genericContext: null);

            yield return new ApiMember("event", reader.GetString(eventDefinition.Name), signature.ParameterTypes[0], CanWrite: false, adder.Attributes.HasFlag(MethodAttributes.Static), !IsPublic(adder), []);
        }
    }

    private static ApiParameter[] ReadParameters(MetadataReader reader, MethodDefinition method, MethodSignature<string> signature)
    {
        return method.GetParameters()
            .Select(reader.GetParameter)
            .Where(static parameter => parameter.SequenceNumber > 0)
            .Select(parameter => new ApiParameter(reader.GetString(parameter.Name), signature.ParameterTypes[parameter.SequenceNumber - 1], ReadDefaultValue(reader, parameter)))
            .ToArray();
    }

    private static string? ReadDefaultValue(MetadataReader reader, Parameter parameter)
    {
        if (parameter.GetDefaultValue() is not { IsNil: false } handle)
        {
            return null;
        }

        var constant = reader.GetConstant(handle);
        return constant.TypeCode is ConstantTypeCode.NullReference ? "null" : ReadConstant(reader, constant);
    }

    private static string ReadConstant(MetadataReader reader, Constant constant)
    {
        return FormattableString.Invariant($"{reader.GetBlobReader(constant.Value).ReadConstant(constant.TypeCode)}");
    }

    private static bool IsPublic(MethodDefinition method)
    {
        return (method.Attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public;
    }

    /// <summary>
    ///     Excludes the names that only a compiler writes.
    /// </summary>
    private static bool IsReadable(string name)
    {
        return name.All(static letter => char.IsAsciiLetterOrDigit(letter) || letter is '_');
    }
}

/// <summary>
///     Writes a type as <see cref="Type.ToString" /> does, for example <c>System.Collections.Generic.IList`1[Autodesk.Revit.DB.ElementId]</c>.
/// </summary>
internal sealed class TypeNameProvider : ISignatureTypeProvider<string, object?>
{
    public static TypeNameProvider Instance { get; } = new();

    public string GetArrayType(string elementType, ArrayShape shape) => $"{elementType}[{new string(',', shape.Rank - 1)}]";
    public string GetByReferenceType(string elementType) => $"{elementType}&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => "System.IntPtr";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => $"{genericType}[{string.Join(",", typeArguments)}]";
    public string GetGenericMethodParameter(object? genericContext, int index) => $"T{index}";
    public string GetGenericTypeParameter(object? genericContext, int index) => $"T{index}";
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
    public string GetPinnedType(string elementType) => elementType;
    public string GetPointerType(string elementType) => $"{elementType}*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => $"System.{typeCode}";
    public string GetSZArrayType(string elementType) => $"{elementType}[]";

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var definition = reader.GetTypeDefinition(handle);
        var name = reader.GetString(definition.Name);

        return definition.GetDeclaringType() is { IsNil: false } declaringType ? $"{GetTypeFromDefinition(reader, declaringType, rawTypeKind)}+{name}" : $"{reader.GetString(definition.Namespace)}.{name}";
    }

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var reference = reader.GetTypeReference(handle);
        var name = reader.GetString(reference.Name);

        return reference.ResolutionScope is { IsNil: false, Kind: HandleKind.TypeReference } declaringType ? $"{GetTypeFromReference(reader, (TypeReferenceHandle)declaringType, rawTypeKind)}+{name}" : $"{reader.GetString(reference.Namespace)}.{name}";
    }

    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind)
    {
        return reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
    }
}
