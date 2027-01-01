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
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents the members that a comparison contains in addition to the public instance members of its objects.
/// </summary>
/// <remarks>
///     The members of one object determine the names, because a comparison contains only the members that each object has.
///     A method with parameters and a disabled member have no value to compare.
/// </remarks>
internal sealed class AdditionalMembers
{
    /// <summary>
    ///     The paths of the members of <see cref="object" /> that Revit calls itself.
    /// </summary>
    private static readonly string[] RootPaths = ["GetType", "ToString", "GetHashCode"];

    private static readonly string MissingMemberType = typeof(MissingMemberException).ToString();

    private readonly Dictionary<string, int> _classPositions;
    private readonly int _rootPathCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AdditionalMembers" /> class.
    /// </summary>
    /// <param name="filter">The members that a person selected.</param>
    /// <param name="declarations">The members of one object without values, first of the base classes and then of the class of the object. The list can be empty if <see cref="ShouldReadDeclarations" /> returns <see langword="false" />.</param>
    public AdditionalMembers(MemberFilter filter, IReadOnlyList<InspectedMember> declarations)
    {
        var rootPaths = filter.IncludeRootMembers ? RootPaths : [];
        var paths = declarations
            .Where(static member => member.DeclaringType is not CSharpTypeName.Root && member.State is not (MemberState.ArgumentsRequired or MemberState.Disabled))
            .Where(member => member.Kind is MemberKind.Field ? filter.IncludeFields : member.Has(MemberAttribute.Private) ? filter.IncludePrivateMembers : member.Has(MemberAttribute.Static))
            .ToLookup(static member => member.Has(MemberAttribute.Static), static member => member.Path);

        _rootPathCount = rootPaths.Length;
        _classPositions = declarations.Where(static member => member.Kind is not MemberKind.Parameter).Select(static member => member.DeclaringType).Prepend(CSharpTypeName.Root).Distinct().Select(static (name, position) => (name, position)).ToDictionary();
        InstancePaths = [..rootPaths, ..paths[false].Distinct()];
        StaticPaths = filter.IncludeStaticMembers ? [..paths[true].Distinct()] : [];
    }

    /// <summary>
    ///     Gets the paths of the members whose values belong to an object.
    /// </summary>
    public IReadOnlyList<string> InstancePaths { get; }

    /// <summary>
    ///     Gets the paths of the members whose values belong to a class.
    /// </summary>
    public IReadOnlyList<string> StaticPaths { get; }

    /// <summary>
    ///     Gets the members at <see cref="StaticPaths" /> with their values for the full name of each class that Revit already returned.
    /// </summary>
    public Dictionary<string, IReadOnlyList<InspectedMember>> StaticMembers { get; } = [];

    /// <summary>
    ///     Determines whether only the members of an object name the additional ones.
    /// </summary>
    /// <param name="filter">The members that a person selected.</param>
    /// <returns><see langword="true" /> if the window requests the members of one object; <see langword="false" /> if the names are the same for each object.</returns>
    public static bool ShouldReadDeclarations(MemberFilter filter)
    {
        return filter.IncludeFields || filter.IncludePrivateMembers || filter.IncludeStaticMembers;
    }

    /// <summary>
    ///     Combines the members of one object.
    /// </summary>
    /// <param name="publicMembers">The public instance members and the parameters.</param>
    /// <param name="instanceMembers">The members in the order of <see cref="InstancePaths" />.</param>
    /// <param name="staticMembers">The members in the order of <see cref="StaticPaths" />.</param>
    /// <returns>The members in the order of the classes. The base classes are first, and the parameters are last.</returns>
    /// <remarks>
    ///     A path finds the member of the most derived class, which overrides the member of <see cref="object" />.
    ///     An object of another class has no member at some paths, or a public member with the same name.
    ///     An object that represents a class has only static members, and they are public members of this object.
    /// </remarks>
    public IReadOnlyList<InspectedMember> Combine(IReadOnlyList<InspectedMember> publicMembers, IReadOnlyList<InspectedMember> instanceMembers, IReadOnlyList<InspectedMember> staticMembers)
    {
        var publicStaticKeys = publicMembers.Where(static member => member.Has(MemberAttribute.Static)).Select(static member => member.Key).ToHashSet();
        var members = instanceMembers.Take(_rootPathCount).Select(static member => member with { DeclaringType = CSharpTypeName.Root })
            .Concat(instanceMembers.Skip(_rootPathCount).Where(static member => member.Kind is MemberKind.Field || member.Has(MemberAttribute.Private)))
            .Concat(staticMembers.Where(member => !publicStaticKeys.Contains(member.Key)))
            .Where(static member => member.Exception?.Type != MissingMemberType)
            .Concat(publicMembers);

        return [..members.OrderBy(member => member.Kind is MemberKind.Parameter ? int.MaxValue : _classPositions.GetValueOrDefault(member.DeclaringType, int.MaxValue))];
    }
}
