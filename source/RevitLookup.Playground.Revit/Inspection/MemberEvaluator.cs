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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.RevitApi;
using RevitLookup.Playground.Revit.Sessions;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Calls the members that a person selects.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="members">The members of the classes.</param>
/// <param name="reader">The reader of the values.</param>
/// <param name="defaultValues">The values of the members that the sample doesn't specify.</param>
internal sealed class MemberEvaluator(EmulatedRevit revit, ObjectMembers members, ObjectReader reader, DefaultValues defaultValues)
{
    private const string TextType = "System.String";

    private readonly ArgumentTypes _argumentTypes = new(revit.Catalog);

    /// <summary>
    ///     Calls a member.
    /// </summary>
    /// <param name="owner">The object with the member.</param>
    /// <param name="request">The name, the arguments, and the transaction of the call.</param>
    /// <returns>
    ///     The member with its new value.
    ///     Outside a transaction, a member that changes the document has the state <see cref="MemberState.Deferred" />.
    ///     If no overload accepts the arguments, the member has the state <see cref="MemberState.Failed" />.
    /// </returns>
    /// <exception cref="ContractException">The object has no such member, Revit has no object for the text of an argument, or Revit rolled back the transaction.</exception>
    public InspectedMember Evaluate(OpenObject owner, EvaluateMemberRequest request)
    {
        // A derived class has priority over its base classes
        var overloads = members.GetMembers(owner.Item)
            .Where(member => member.Parameter is null && member.Declaration.Name == request.MemberName)
            .GroupBy(static member => member.DeclaringType)
            .Reverse()
            .SelectMany(static group => group)
            .ToArray();

        if (overloads.Length == 0)
        {
            throw new ContractException(new NotFoundError { MissingPart = request.MemberName });
        }

        string? reason = null;
        var member = request.Arguments.Count == 0 ? SelectMember(overloads) : SelectOverload(overloads, request.Arguments, owner.Document, out reason);
        var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, request.Units);

        if (member is null)
        {
            return overloads[0].Description with { State = MemberState.Failed, Exception = new MemberException { Type = "System.ArgumentException", Message = reason! } };
        }

        if (member.State is MemberState.Disabled || (member.State is MemberState.ArgumentsRequired && request.Arguments.Count == 0))
        {
            return member.Description;
        }

        if (member.ChangesDocument && !request.IsInTransaction)
        {
            return member.Description with { State = MemberState.Deferred };
        }

        if (member.State is MemberState.Pending && request.Arguments.Count == 0)
        {
            return reader.Read(owner, member, format);
        }

        if (request.IsInTransaction && owner.Element is { } element)
        {
            revit.Commit(() =>
            {
                var restore = Change(element, member.Declaration.Name);

                return new ModelTransaction { Name = $"Evaluate {member.Declaration.Name}", ModifiedElements = [element], Undo = restore };
            });
        }

        return reader.CreateResult(owner, member, Call(owner, member.Declaration, request.Arguments), format);
    }

    private static ObjectMember SelectMember(IReadOnlyList<ObjectMember> overloads)
    {
        return overloads.FirstOrDefault(static member => member.State is not MemberState.ArgumentsRequired) ?? overloads[0];
    }

    private ObjectMember? SelectOverload(IReadOnlyList<ObjectMember> members, IReadOnlyList<string> arguments, SampleDocument? document, out string? reason)
    {
        reason = null;
        string? missingText = null;

        // Each text describes a string, so the overloads with fewer strings are first
        var overloads = members
            .Where(member => member.Declaration.Parameters?.Count == arguments.Count)
            .OrderBy(static member => member.Declaration.Parameters!.Count(static parameter => parameter.Type == TextType))
            .ToArray();

        foreach (var overload in overloads)
        {
            var wrongArgument = overload.Declaration.Parameters!.Zip(arguments).FirstOrDefault(argument => !_argumentTypes.Accepts(argument.First, argument.Second, document, revit.Session));

            if (wrongArgument is not ({ } parameter, var text))
            {
                return overload;
            }

            if (_argumentTypes.IsReference(parameter))
            {
                missingText ??= text;
            }

            if (overloads.Length == 1)
            {
                reason = $"The argument '{parameter.Name}' of '{overload.Declaration.Name}' requires a value of the type '{TypeName.Shorten(parameter.Type)}', but the text is '{text}'.";
            }
        }

        if (missingText is not null)
        {
            throw new ContractException(new NotFoundError { MissingPart = missingText });
        }

        reason ??= $"The arguments ({string.Join(", ", arguments)}) do not match the parameters of '{members[0].Declaration.Name}'.";

        return null;
    }

    private SampleValue Call(OpenObject owner, ApiMember member, IReadOnlyList<string> arguments)
    {
        return (owner.Item, member.Name, arguments) switch
        {
            (SampleElement element, "LookupParameter", [var name]) => element.Parameters.FirstOrDefault(parameter => parameter.Name == name) is { } parameter ? parameter : NullObject,
            (SampleElement element, "GetParameters", [var name]) => Collection(element.Parameters.Where(parameter => parameter.Name == name).ToArray()),
            (SampleDocument document, "GetElement", [var id]) => document.FindElement(id) is { } element ? element : NullObject,
            _ => defaultValues.Create(owner.Item, member)
        };
    }

    /// <summary>
    ///     Applies the changes that other members of the element show.
    /// </summary>
    /// <returns>The function that undoes the changes.</returns>
    private static Action Change(SampleElement element, string memberName)
    {
        return memberName switch
        {
            "Flip" when element.FindValue("Flipped") is bool isFlipped => element.Write("Flipped", !isFlipped),
            "flipHand" when element.FindValue("HandFlipped") is bool isHandFlipped => element.Write("HandFlipped", !isHandFlipped),
            "flipFacing" when element.FindValue("FacingFlipped") is bool isFacingFlipped => element.Write("FacingFlipped", !isFacingFlipped),
            _ => static () => { }
        };
    }
}
