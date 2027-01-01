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

namespace RevitLookup.Contracts.Inspection.Members;

/// <summary>
///     Represents a call of a member.
/// </summary>
public sealed record EvaluateMemberRequest
{
    /// <summary>
    ///     Gets or initializes the identifier of the object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the <see cref="InspectedMember.Name" /> of the member.
    /// </summary>
    public required string MemberName { get; init; }

    /// <summary>
    ///     Gets or initializes the <see cref="MemberParameter.Type" /> of each parameter, or <see langword="null" /> to select the overload by the arguments.
    /// </summary>
    /// <remarks>The types are necessary for overloads that accept the same text, for example <c>GetElement(ElementId)</c> and <c>GetElement(string)</c>.</remarks>
    public IReadOnlyList<string>? ParameterTypes { get; init; }

    /// <summary>
    ///     Gets or initializes the texts of the arguments in the order of <see cref="InspectedMember.Parameters" />.
    /// </summary>
    public required IReadOnlyList<string> Arguments { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the member runs in a transaction, which it can require to change the model.
    /// </summary>
    public required bool IsInTransaction { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of elements in <see cref="Values.CollectionValue.FirstItems" />.
    /// </summary>
    public required int MaxItemCount { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of characters in the text of a value.
    /// </summary>
    public required int MaxTextLength { get; init; }

    /// <summary>
    ///     Gets or initializes the units of the quantities.
    /// </summary>
    /// <value>
    ///     Defaults to <see cref="QuantityUnitSystem.Project" />.
    /// </value>
    public QuantityUnitSystem Units { get; init; }
}
