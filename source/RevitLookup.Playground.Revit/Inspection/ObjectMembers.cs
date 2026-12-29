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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents the members of the classes with the rules of their descriptors.
/// </summary>
/// <param name="catalog">The Revit API of the version.</param>
internal sealed class ObjectMembers(ApiCatalog catalog)
{
    private static readonly HashSet<string> DisabledMembers = ["Dispose", "RefreshData", "SaveAndClose", "PickElementsByRectangle", "PickPoint"];

    /// <summary>
    ///     The members that a descriptor calls with every argument of the model.
    /// </summary>
    private static readonly HashSet<string> ResolvedMembers =
    [
        "BoundingBox", "CanBeHidden", "Geometry", "GetBoundarySegments", "GetDependentElements", "GetEndPoint", "GetEntity", "GetMaterialArea", "GetMaterialIds", "GetMaterialVolume", "GetPhaseStatus",
        "FindInserts", "IsCreatedPhaseOrderValid", "IsDemolishedPhaseOrderValid", "IsHidden", "IsPhaseCreatedValid", "IsPhaseDemolishedValid", "IsWallCrossSectionValid"
    ];

    private static readonly string[] ChangingVerbs = ["Change", "Clear", "Close", "Convert", "Create", "Delete", "Disable", "Duplicate", "Enable", "Flip", "Load", "Regenerate", "Reload", "Remove", "Reset", "Rotate", "Save", "Unload"];

    /// <summary>
    ///     The class from which every other class derives. The JSON of the Revit API doesn't contain it.
    /// </summary>
    private static readonly ApiType RootType = new()
    {
        Name = ObjectMember.RootTypeName,
        Members =
        [
            new ApiMember { Kind = MemberKind.Method, Name = "GetType", ReturnType = "System.Type" },
            new ApiMember { Kind = MemberKind.Method, Name = "ToString", ReturnType = "System.String" },
            new ApiMember { Kind = MemberKind.Method, Name = "Equals", ReturnType = "System.Boolean", Parameters = [CreateObjectParameter("obj")] },
            new ApiMember { Kind = MemberKind.Method, Name = "Equals", ReturnType = "System.Boolean", IsStatic = true, Parameters = [CreateObjectParameter("objA"), CreateObjectParameter("objB")] },
            new ApiMember { Kind = MemberKind.Method, Name = "ReferenceEquals", ReturnType = "System.Boolean", IsStatic = true, Parameters = [CreateObjectParameter("objA"), CreateObjectParameter("objB")] },
            new ApiMember { Kind = MemberKind.Method, Name = "GetHashCode", ReturnType = "System.Int32" }
        ]
    };

    private readonly ArgumentTypes _argumentTypes = new(catalog);
    private readonly Dictionary<(string Type, bool IsClass), ObjectMember[]> _members = [];
    private readonly Lock _lock = new();

    /// <summary>
    ///     Selects the full names of the base classes.
    /// </summary>
    /// <param name="typeName">The full name of the class.</param>
    /// <returns>The names from the nearest class.</returns>
    public IReadOnlyList<string> GetBaseTypes(string typeName)
    {
        return catalog.GetHierarchy(typeName).Skip(1).Select(static type => type.Name).ToArray();
    }

    /// <summary>
    ///     Selects the members of an object.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <returns>The members in the order of LookupEngine, first of the most distant base class and last of the class itself, and then the parameters from <see cref="GetParameters" />.</returns>
    public IEnumerable<ObjectMember> GetMembers(SampleObject item)
    {
        ObjectMember[]? members;
        lock (_lock)
        {
            if (!_members.TryGetValue((item.Type, item.IsClass), out members))
            {
                var hierarchy = item.Definition is { } definition ? [definition] : catalog.GetHierarchy(item.Type).ToArray();
                _members[(item.Type, item.IsClass)] = members = CreateMembers(hierarchy, item.IsClass).ToArray();
            }
        }

        return members.Concat(GetParameters(item).Select(static parameter => CreateMember(parameter.Element, parameter)));
    }

    /// <summary>
    ///     Selects the parameters of an object.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <returns>The parameters of an element or of a collection that contains only the parameters of one element. Another object has none.</returns>
    public static IReadOnlyList<SampleParameter> GetParameters(SampleObject item)
    {
        return item switch
        {
            SampleElement element => element.Parameters,
            OpenCollection collection => collection.Parameters,
            _ => []
        };
    }

    private IEnumerable<ObjectMember> CreateMembers(ApiType[] hierarchy, bool isClass)
    {
        var isStatic = isClass || hierarchy.Length > 0 && hierarchy.All(static type => type.Members.All(static member => member.IsStatic));
        var signatures = new HashSet<string>();
        var classes = new Stack<IReadOnlyList<ObjectMember>>();

        foreach (var type in hierarchy)
        {
            // A class that overrides a member hides the declaration of its base class
            classes.Push([..type.Members.Concat(DescriptorExtensions.Get(type.Name)).Where(member => signatures.Add(GetSignature(member))).Select(member => CreateMember(type.Name, member))]);
        }

        // LookupEngine lists the overridden members of this class too
        classes.Push([..RootType.Members.Select(member => CreateMember(RootType.Name, member))]);

        return classes
            .SelectMany(static members => members)
            .Where(member => !isStatic || member.Declaration.IsStatic)
            .Select(member => member with { BelongsToStaticClass = isStatic });
    }

    private static ApiParameter CreateObjectParameter(string name)
    {
        return new ApiParameter { Name = name, Type = ObjectMember.RootTypeName };
    }

    private static string GetSignature(ApiMember member)
    {
        var parameterTypes = member.Parameters?.Select(static parameter => parameter.Type) ?? [];

        return $"{member.Kind} {member.Name}({string.Join(',', parameterTypes)})";
    }

    private ObjectMember CreateMember(string declaringType, ApiMember member)
    {
        var state = GetState(member);

        return new ObjectMember
        {
            Declaration = member,
            DeclaringType = declaringType,
            State = state,
            ChangesDocument = state is not MemberState.Disabled && HasEffect(member) && member.Name is not ("Close" or "Save" or "SaveAs"),
            Description = new InspectedMember
            {
                Kind = member.Kind,
                Name = member.Name,
                DeclaringType = declaringType,
                ReturnType = member.ReturnType!,
                Attributes = GetAttributes(member),
                CanWrite = member.CanWrite,
                Parameters = member.Parameters?.Select(CreateParameter).ToArray(),
                Options = catalog.GetEnumerationNames(member.ReturnType!),
                State = state
            }
        };
    }

    private static ObjectMember CreateMember(SampleElement element, SampleParameter parameter)
    {
        var declaration = new ApiMember { Kind = MemberKind.Parameter, Name = parameter.Name, ReturnType = parameter.StorageType, CanWrite = !parameter.IsReadOnly };

        return new ObjectMember
        {
            Declaration = declaration,
            DeclaringType = element.Type,
            State = MemberState.Pending,
            Parameter = parameter,
            Description = new InspectedMember
            {
                Kind = MemberKind.Parameter,
                Name = parameter.Name,
                Group = parameter.Group,
                BuiltInParameter = parameter.BuiltInParameter,
                Guid = element.Parameters.Count(other => other.Name == parameter.Name) > 1 ? parameter.Guid : null,
                DeclaringType = element.Type,
                ReturnType = parameter.StorageType,
                CanWrite = declaration.CanWrite,
                Options = parameter.Options,
                State = MemberState.Pending
            }
        };
    }

    private MemberParameter CreateParameter(ApiParameter parameter)
    {
        return new MemberParameter { Name = parameter.Name, Type = parameter.Type, DefaultValue = parameter.DefaultValue, Options = _argumentTypes.GetOptions(parameter) };
    }

    private static MemberAttribute[]? GetAttributes(ApiMember member)
    {
        return (member.IsStatic, member.IsPrivate) switch
        {
            (true, true) => [MemberAttribute.Static, MemberAttribute.Private],
            (true, false) => [MemberAttribute.Static],
            (false, true) => [MemberAttribute.Private],
            _ => null
        };
    }

    private static MemberState GetState(ApiMember member)
    {
        return member switch
        {
            _ when DisabledMembers.Contains(member.Name) => MemberState.Disabled,
            { Parameters.Count: > 0 } when !ResolvedMembers.Contains(member.Name) => MemberState.ArgumentsRequired,
            _ when DescriptorExtensions.HasParameters(member) => MemberState.ArgumentsRequired,
            _ when HasEffect(member) => MemberState.Deferred,
            _ => MemberState.Pending
        };
    }

    private static bool HasEffect(ApiMember member)
    {
        return member switch
        {
            { Kind: MemberKind.Method or MemberKind.Extension, ReturnType: "System.Void" } => true,
            { Kind: MemberKind.Method } => ChangingVerbs.Any(verb => member.Name.StartsWith(verb, StringComparison.OrdinalIgnoreCase)),
            _ => false
        };
    }
}
