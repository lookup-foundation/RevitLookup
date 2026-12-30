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

using System.Collections;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Calls;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Contains extension members for <see cref="InspectedMember" />.
/// </summary>
internal static class InspectedMemberExtensions
{
    private const string VariantsType = "LookupEngine.Abstractions.Decomposition.Containers.Variants`1";

    /// <summary>
    ///     Defines extensions for the members of one object.
    /// </summary>
    /// <param name="members">The members.</param>
    extension(IReadOnlyList<InspectedMember> members)
    {
        /// <summary>
        ///     Gets a value indicating whether the object is a set of variants, which LookupEngine creates for a member with several arguments.
        /// </summary>
        public bool HasVariants => members.Any(static member => member.DeclaringType.StartsWith(VariantsType, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Defines extensions for <see cref="InspectedMember" />.
    /// </summary>
    /// <param name="member">The member.</param>
    extension(InspectedMember member)
    {
        /// <summary>
        ///     Gets the name with the types of the parameters, for example <c>GetMaterialIds(bool)</c> or <c>Parse&lt;TEnum&gt;(string)</c>.
        /// </summary>
        public string Title => member.Kind switch
        {
            MemberKind.Method when member.TypeParameters is { } typeParameters => $"{member.Name}<{string.Join(", ", typeParameters)}>({member.ParameterTypes})",
            MemberKind.Method or MemberKind.Extension => $"{member.Name}({member.ParameterTypes})",
            MemberKind.Property when member.HasParameters => $"{member.Name}[{member.ParameterTypes}]",
            _ => member.Name
        };

        /// <summary>
        ///     Gets the name that the list shows.
        /// </summary>
        /// <remarks>The types of the parameters are visible only if a person assigns the arguments.</remarks>
        public string DisplayName => member is { Kind: MemberKind.Method or MemberKind.Extension, State: not MemberState.ArgumentsRequired } ? $"{member.Name}()" : member.Title;

        /// <summary>
        ///     Gets the declaration in the notation of C#.
        /// </summary>
        /// <remarks>No class declares a parameter, and its text contains the type of the value and the identifier in the Revit API or the GUID.</remarks>
        public string Signature => member.Kind is MemberKind.Parameter ? $"{TypeName.Shorten(member.ReturnType)} parameter {member.Identifier}".TrimEnd() : $"{TypeName.Shorten(member.ReturnType)} {TypeName.Shorten(member.DeclaringType)}.{member.Title}";

        /// <summary>
        ///     Gets the name of a parameter in the Revit API or its GUID, or <see langword="null" /> if the member has neither.
        /// </summary>
        public string? Identifier => member.BuiltInParameter ?? member.Guid?.ToString();

        /// <summary>
        ///     Gets the path from the object to the member.
        /// </summary>
        public string Path => InspectionPath.CreateMemberPath(member);

        /// <summary>
        ///     Gets the identifier of the member.
        /// </summary>
        public MemberKey Key => new() { Kind = member.Kind, DeclaringType = member.DeclaringType, Title = member.Kind is MemberKind.Parameter ? member.Path : member.Title };

        /// <summary>
        ///     Gets a value indicating whether the member returns the enumerator of the object.
        /// </summary>
        /// <remarks>
        ///     The <c>foreach</c> statement of C# recognizes a collection by the same method.
        ///     An explicit implementation has the name of the interface before the name of the method.
        /// </remarks>
        public bool IsEnumerator => member is { Kind: MemberKind.Method, HasParameters: false } && (member.Name is nameof(IEnumerable.GetEnumerator) || member.Name.EndsWith($".{nameof(IEnumerable.GetEnumerator)}", StringComparison.Ordinal));

        /// <summary>
        ///     Gets a value indicating whether the member has parameters.
        /// </summary>
        public bool HasParameters => member.Parameters is { Count: > 0 };

        /// <summary>
        ///     Gets the reason why the window can't evaluate a member with the state <see cref="MemberState.ArgumentsRequired" />, or <see langword="null" /> if a person can assign its arguments.
        /// </summary>
        /// <remarks>The response contains no parameters of an extension.</remarks>
        public string? Limitation => member switch
        {
            { State: not MemberState.ArgumentsRequired } => null,
            { TypeParameters: not null } => "Only a C# script can call a generic method.",
            { HasParameters: true } => member.Parameters!.Select(ArgumentInput.FindLimitation).FirstOrDefault(limitation => limitation is not null),
            { Kind: MemberKind.Property } => "The property has only a setter.",
            _ => "Only a C# script can call an extension with parameters."
        };

        /// <summary>
        ///     Determines whether the member has an attribute.
        /// </summary>
        /// <param name="attribute">The attribute.</param>
        /// <returns><see langword="true" /> if the member has the attribute; otherwise, <see langword="false" />.</returns>
        public bool Has(MemberAttribute attribute)
        {
            return member.Attributes is { } attributes && attributes.Contains(attribute);
        }

        private string ParameterTypes => string.Join(", ", (member.Parameters ?? []).Select(parameter => TypeName.Shorten(parameter.Type)));
    }
}
