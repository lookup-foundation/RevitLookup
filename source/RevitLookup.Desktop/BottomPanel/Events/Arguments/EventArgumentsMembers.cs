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

namespace RevitLookup.Desktop.BottomPanel.Events.Arguments;

/// <summary>
///     Represents the members that describe the arguments of one event.
/// </summary>
/// <remarks>The base class of all arguments isn't specific to an event. If the other classes have no value, the events are equal.</remarks>
internal sealed record EventArgumentsMembers
{
    /// <summary>
    ///     The member of the base class that states whether an add-in canceled the operation.
    /// </summary>
    public const string CancellationMember = "IsCancelled";

    private EventArgumentsMembers()
    {
    }

    /// <summary>
    ///     Gets the members with a value.
    /// </summary>
    public required IReadOnlyList<InspectedMember> Members { get; init; }

    /// <summary>
    ///     Gets the class of the arguments, or <see langword="null" /> if it is unknown.
    /// </summary>
    public required string? ClassName { get; init; }

    /// <summary>
    ///     Gets the paths that Revit reads: the members and the state of the cancellation.
    /// </summary>
    public required IReadOnlyList<string> Paths { get; init; }

    /// <summary>
    ///     Gets the reason why Revit can't return the declarations, or <see langword="null" />.
    /// </summary>
    public string? Failure { get; init; }

    /// <summary>
    ///     Creates an <see cref="EventArgumentsMembers" /> from the declarations of the arguments.
    /// </summary>
    /// <param name="declarations">The members, first of the base classes and then of the class.</param>
    /// <returns>The <see cref="EventArgumentsMembers" />.</returns>
    public static EventArgumentsMembers Create(IReadOnlyList<InspectedMember> declarations)
    {
        var revitMembers = declarations.Where(member => !member.DeclaringType.StartsWith("System.", StringComparison.Ordinal)).ToArray();
        var baseClass = revitMembers.FirstOrDefault()?.DeclaringType;
        var members = revitMembers.Where(member => member.State is MemberState.Pending && !member.Has(MemberAttribute.Private) && !member.Has(MemberAttribute.Static) && member.DeclaringType != baseClass).ToArray();

        return new EventArgumentsMembers
        {
            Members = members,
            ClassName = revitMembers.LastOrDefault()?.DeclaringType,
            Paths = [.. members.Select(member => member.Path), .. revitMembers.Where(member => member.Name is CancellationMember).Select(member => member.Path)]
        };
    }
}
