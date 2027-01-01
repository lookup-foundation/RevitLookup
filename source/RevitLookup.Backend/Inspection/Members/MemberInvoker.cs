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

using System.Reflection;
using LookupEngine.Abstractions;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Members;
using EngineState = LookupEngine.Abstractions.Enums.MemberState;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Calls a member of an object with the arguments of a request.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="composer">The reader of the objects.</param>
/// <param name="catalog">The declared members of the types.</param>
/// <param name="converter">The converter of the values.</param>
/// <param name="argumentParser">The parser of the arguments.</param>
/// <param name="transactions">The transactions of the documents.</param>
/// <param name="timeProvider">The clock of the calls.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class MemberInvoker<TDocument>(ObjectComposer<TDocument> composer, MemberCatalog catalog, ValueConverter<TDocument> converter, ArgumentParser<TDocument> argumentParser, IRevitTransactions<TDocument> transactions, TimeProvider timeProvider) where TDocument : class
{
    private const string TransactionName = "Evaluate member";

    /// <summary>
    ///     Calls one member.
    /// </summary>
    /// <param name="request">The member and its arguments.</param>
    /// <param name="batch">The batch that opens the value.</param>
    /// <returns>The member with its new value.</returns>
    /// <exception cref="ContractException">The object has no such member, the text of an argument is wrong, or Revit rolled back the transaction.</exception>
    public InspectedMember Invoke(EvaluateMemberRequest request, ObjectBatch<TDocument> batch)
    {
        var source = batch.Resolve(request.ObjectId);
        var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, request.Units);
        var members = new MemberList<TDocument>(composer, source);
        var member = members.Find(request.MemberName, request.ParameterTypes) ?? throw new ContractException(new NotFoundError { MissingPart = request.MemberName });
        var type = source.Type;
        ArgumentException? rejection = null;
        var overloads = request.ParameterTypes is null ? members.AllMembers.Where(overload => overload.PlainName == request.MemberName) : [member];
        var call = request.Arguments.Count == 0 ? CreateCall(member) : CreateCall(source, request.MemberName, overloads, request.Arguments, out rejection);

        if (call is null)
        {
            return rejection is null ? ConvertMember() : ConvertMember() with { State = MemberState.Failed, Exception = rejection.ToMemberExceptionInfo() };
        }

        if (request.IsInTransaction)
        {
            transactions.RunInTransaction(source.Document ?? throw new ContractException(new DocumentClosedError()), TransactionName, () =>
            {
                member = call.Invoke();

                return member.State is EngineState.Evaluated;
            });
        }
        else
        {
            member = call.Invoke();
        }

        return ConvertMember();

        InspectedMember ConvertMember()
        {
            return converter.ConvertMember(member, catalog.Describe(member, type), member.PathStep, source, format, batch);
        }
    }

    private Func<DecomposedMember>? CreateCall(DecomposedMember member)
    {
        if (!member.CanEvaluate || member.IsUnsupported)
        {
            return null;
        }

        return () =>
        {
            composer.Evaluate(member);

            return member;
        };
    }

    private Func<DecomposedMember>? CreateCall(InspectedSource<TDocument> source, string name, IEnumerable<DecomposedMember> members, IReadOnlyList<string> texts, out ArgumentException? rejection)
    {
        var overloads = members
            .Where(static member => member.State is not EngineState.Disabled)
            .Select(static member => (Member: member, Parameters: member.MemberInfo?.GetMemberParameters() ?? []))
            .Where(overload => overload.Parameters.Length == texts.Count)
            .OrderBy(static overload => overload.Parameters.Count(static parameter => parameter.ParameterType == typeof(string)))
            .ThenBy(static overload => overload.Member.Depth)
            .ToArray();

        rejection = null;

        foreach (var (member, parameters) in overloads)
        {
            if (member.IsGeneric)
            {
                rejection = new ArgumentException("Only a C# script can call a generic method.");
                continue;
            }

            var arguments = new object?[parameters.Length];
            var wrongParameter = Array.Find(parameters, parameter => !argumentParser.TryParse(texts[parameter.Position], parameter, source.Document, out arguments[parameter.Position]));

            if (wrongParameter is null)
            {
                return () => Invoke(member, source, arguments);
            }

            if (overloads.Length == 1)
            {
                throw new ContractException(new InvalidArgumentError
                {
                    ParameterName = wrongParameter.Name ?? string.Empty,
                    Message = argumentParser.DescribeError(texts[wrongParameter.Position], wrongParameter.ParameterType, source.Document)
                });
            }
        }

        rejection ??= new ArgumentException($"The arguments ({string.Join(", ", texts)}) do not match the parameters of '{name}'.");

        return null;
    }

    private DecomposedMember Invoke(DecomposedMember member, InspectedSource<TDocument> source, object?[] arguments)
    {
        var state = EngineState.Evaluated;
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread();
        var start = timeProvider.GetTimestamp();
        object? result;

        try
        {
            composer.Wait(member.PlainName);
            var method = member.MemberInfo as MethodInfo ?? ((PropertyInfo)member.MemberInfo!).GetMethod!;
            result = method.Invoke(method.IsStatic ? null : source.Value, arguments);
        }
        catch (TargetInvocationException exception)
        {
            result = exception.InnerException;
            state = EngineState.Failed;
        }

        var computationTime = timeProvider.GetElapsedTime(start).TotalMilliseconds;
        allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBytes;

        return new DecomposedMember
        {
            Depth = member.Depth,
            Name = member.Name,
            DeclaringTypeName = member.DeclaringTypeName,
            DeclaringTypeFullName = member.DeclaringTypeFullName,
            MemberAttributes = member.MemberAttributes,
            MemberInfo = member.MemberInfo,
            ComputationTime = computationTime,
            AllocatedBytes = allocatedBytes,
            State = state,
            Value = composer.ReadValue(result, source.Document)
        };
    }
}
