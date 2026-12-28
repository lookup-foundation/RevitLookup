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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Inspection;

/// <summary>
///     Calls the members that a person selects.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="members">The members of the classes.</param>
/// <param name="reader">The reader of the values.</param>
/// <param name="defaultValues">The values of the members that the sample doesn't specify.</param>
internal sealed class MemberEvaluator(EmulatedRevit revit, ObjectMembers members, ObjectReader reader, DefaultValues defaultValues)
{
    // The request has no limits for the value, therefore the response contains the whole text and the identifier of a collection
    private static readonly ReadLimits Limits = new(0, int.MaxValue);

    /// <summary>
    ///     Calls a member.
    /// </summary>
    /// <param name="owner">The object with the member.</param>
    /// <param name="request">The name, the arguments, and the transaction of the call.</param>
    /// <returns>The member with its new value. Outside a transaction, a member that changes the document has the state <see cref="MemberState.Deferred" />.</returns>
    /// <exception cref="ContractException">The object has no such member, or Revit rolled back the transaction.</exception>
    public InspectedMember Evaluate(OpenObject owner, EvaluateMemberRequest request)
    {
        var member = members.GetMembers(owner.Item).FirstOrDefault(member => member.Declaration.Name == request.MemberName && HasArguments(member, request.Arguments.Count))
                     ?? throw new ContractException(new NotFoundError { MissingPart = $"{request.MemberName}({string.Join(", ", request.Arguments)})" });

        if (member.State is MemberState.Disabled || (member.ChangesDocument && !request.IsInTransaction))
        {
            return member.Description;
        }

        if (member.State is MemberState.Pending && request.Arguments.Count == 0)
        {
            return reader.Read(owner, member, Limits);
        }

        if (request.IsInTransaction && owner.Element is { } element)
        {
            revit.Commit(() =>
            {
                Change(element, member.Declaration.Name);

                return new ModelTransaction { Name = $"Evaluate {member.Declaration.Name}", ModifiedElements = [element] };
            });
        }

        return reader.CreateResult(owner, member, defaultValues.Create(owner.Item, member.Declaration), Limits);
    }

    private static bool HasArguments(ObjectMember member, int count)
    {
        var parameterCount = member.Declaration.Parameters?.Count ?? 0;

        return parameterCount == count || (count == 0 && member.State is MemberState.Pending);
    }

    /// <summary>
    ///     Applies the changes that other members of the element show.
    /// </summary>
    private static void Change(SampleElement element, string memberName)
    {
        switch (memberName)
        {
            case "Flip" when element.FindValue("Flipped") is bool isFlipped:
                element.Write("Flipped", !isFlipped);
                if (element.FindValue("Orientation") is InspectedValue and VectorValue orientation)
                {
                    // The negation of zero returns -0
                    element.Write("Orientation", Vector(0 - orientation.X, 0 - orientation.Y, orientation.Z));
                }

                break;
            case "flipHand" when element.FindValue("HandFlipped") is bool isHandFlipped:
                element.Write("HandFlipped", !isHandFlipped);
                break;
            case "flipFacing" when element.FindValue("FacingFlipped") is bool isFacingFlipped:
                element.Write("FacingFlipped", !isFacingFlipped);
                break;
        }
    }
}
