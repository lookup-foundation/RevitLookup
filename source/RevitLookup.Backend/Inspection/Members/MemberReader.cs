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
using System.Reflection;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using EngineState = LookupEngine.Abstractions.Enums.MemberState;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Reads the values of members and calls members with arguments.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="objectPaths">The paths of the objects.</param>
/// <param name="elementParameters">The parameters of the objects.</param>
/// <param name="transactions">The transactions of the documents.</param>
/// <param name="composer">The reader of the objects.</param>
/// <param name="converter">The converter of the values.</param>
/// <param name="argumentParser">The parser of the arguments.</param>
/// <param name="registry">The open objects.</param>
/// <param name="catalog">The declared members of the types.</param>
/// <param name="timeProvider">The clock of the time limit.</param>
/// <remarks>Only the Revit thread runs the steps.</remarks>
internal sealed class MemberReader<TDocument>(IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements, ObjectPaths<TDocument> objectPaths, ElementParameters<TDocument> elementParameters, IRevitTransactions<TDocument> transactions, ObjectComposer<TDocument> composer, ValueConverter<TDocument> converter, ArgumentParser<TDocument> argumentParser, ObjectRegistry<TDocument> registry, MemberCatalog catalog, TimeProvider timeProvider) where TDocument : class
{
    private const string TransactionName = "Evaluate member";

    /// <summary>
    ///     Creates a reader with an empty catalog.
    /// </summary>
    /// <returns>The reader, which adds no type to the catalog of this one.</returns>
    /// <remarks>A catalog prevents the unload of its types, for example of the types that a script declares.</remarks>
    public MemberReader<TDocument> WithEmptyCatalog()
    {
        return new MemberReader<TDocument>(revitObjects, elements, objectPaths, elementParameters, transactions, composer, converter, argumentParser, registry, new MemberCatalog(argumentParser.GetKind), timeProvider);
    }

    /// <summary>
    ///     Reads the members of a request, one member in each step.
    /// </summary>
    /// <param name="request">The objects, the members, and the limits.</param>
    /// <param name="batch">The batch that opens the values.</param>
    /// <returns>The steps. The last one returns the members of each object.</returns>
    /// <remarks>The steps read at least one member, regardless of the time limit.</remarks>
    public IEnumerable<ReadMembersResult?> Read(ReadMembersRequest request, ObjectBatch<TDocument> batch)
    {
        var start = timeProvider.GetTimestamp();
        var timeLimit = TimeSpan.FromMilliseconds(request.TimeLimitMilliseconds);
        var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, request.Units);
        var paths = request.MemberPaths?.Select(PathStep.Parse).ToList();
        var objects = new List<InspectedMembers>(request.ObjectIds.Count);
        var isMemberRead = false;

        foreach (var objectId in request.ObjectIds)
        {
            var members = new List<InspectedMember>();
            objects.Add(new InspectedMembers { ObjectId = objectId, Members = members });

            if (IsTimeOver())
            {
                var type = registry.GetObjectType(objectId);
                var parameters = registry.GetParameters(objectId);
                members.AddRange(paths?.Select(path => CreatePendingMember(type, parameters, path)) ?? catalog.GetMembers(type, new MemberFilter()).Concat(parameters));
                yield return null;
                continue;
            }

            var source = registry.Resolve(objectId);
            if (source.Exception is { } exception)
            {
                members.AddRange(paths?.Select(path => CreateUnknownMember(typeof(object), path[^1].ToString()) with { State = MemberState.Failed, Exception = exception.ToMemberException() }) ?? []);
                yield return null;
                continue;
            }

            var steps = paths is null ? ReadMembers(source) : ReadPaths(objectId, source, paths);

            foreach (var member in steps)
            {
                if (member is not null)
                {
                    members.Add(member);
                }

                yield return null;
            }
        }

        yield return new ReadMembersResult { Objects = objects };
        yield break;

        IEnumerable<InspectedMember?> ReadMembers(InspectedSource<TDocument> source)
        {
            var type = source.Type;

            foreach (var member in new MemberList<TDocument>(composer, source).Members)
            {
                if (member.State is EngineState.Pending && !IsTimeOver())
                {
                    registry.EnsureExists(source);
                    composer.Evaluate(member);
                    isMemberRead = true;
                }

                yield return Convert(member, member.PathStep, type, source, format, batch);
            }

            foreach (var parameter in elementParameters.GetParameters(source.Value))
            {
                if (IsTimeOver())
                {
                    yield return elementParameters.Describe(parameter, source.Value);
                    continue;
                }

                registry.EnsureExists(source);
                isMemberRead = true;
                yield return ReadParameter(parameter, source, format, batch);
            }
        }

        IEnumerable<InspectedMember?> ReadPaths(string objectId, InspectedSource<TDocument> source, List<IReadOnlyList<PathStep>> selectedPaths)
        {
            var type = source.Type;
            var members = new MemberList<TDocument>(composer, source);

            foreach (var path in selectedPaths)
            {
                if (IsTimeOver())
                {
                    yield return CreatePendingMember(type, registry.GetParameters(objectId), path);
                    continue;
                }

                registry.EnsureExists(source);
                var parameterKey = PathStep.FindParameterKey(path);
                var reader = new PathReader<TDocument>(revitObjects, elements, objectPaths, composer, members, parameterKey is null ? path : [..path.Take(path.Count - 2)]);

                while (reader.ReadNext())
                {
                    yield return null;
                    registry.EnsureExists(source);
                }

                isMemberRead = true;

                if (parameterKey is not null && reader.MissingStep is null)
                {
                    if (elementParameters.FindParameter(reader.Source.Value, parameterKey) is { } parameter)
                    {
                        yield return ReadParameter(parameter, reader.Source, format, batch);
                        continue;
                    }

                    reader = new PathReader<TDocument>(revitObjects, elements, objectPaths, composer, members, path);

                    while (reader.ReadNext())
                    {
                        yield return null;
                        registry.EnsureExists(source);
                    }
                }

                yield return reader.Member is { } member
                    ? Convert(member, reader.StepText, reader.Owner.Type, reader.Owner, format, batch)
                    : CreateMissingMember(reader.Owner.Type, reader.MissingStep!);
            }
        }

        bool IsTimeOver()
        {
            return isMemberRead && timeProvider.GetElapsedTime(start) >= timeLimit;
        }
    }

    /// <summary>
    ///     Calls one member.
    /// </summary>
    /// <param name="request">The member and its arguments.</param>
    /// <param name="batch">The batch that opens the value.</param>
    /// <returns>The member with its new value.</returns>
    /// <exception cref="ContractException">The object has no such member, the text of an argument is wrong, or Revit rolled back the transaction.</exception>
    public InspectedMember Evaluate(EvaluateMemberRequest request, ObjectBatch<TDocument> batch)
    {
        var source = registry.Resolve(request.ObjectId);
        var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, request.Units);
        var members = new MemberList<TDocument>(composer, source);
        var member = members.Find(request.MemberName, request.ParameterTypes) ?? throw new ContractException(new NotFoundError { MissingPart = request.MemberName });
        var type = source.Type;
        ArgumentException? rejection = null;
        var overloads = request.ParameterTypes is null ? members.AllMembers.Where(overload => overload.PlainName == request.MemberName) : [member];
        var call = request.Arguments.Count == 0 ? CreateCall(member) : CreateCall(source, request.MemberName, overloads, request.Arguments, out rejection);

        if (call is null)
        {
            return rejection is null ? ConvertMember() : ConvertMember() with { State = MemberState.Failed, Exception = rejection.ToMemberException() };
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
            return Convert(member, member.PathStep, type, source, format, batch);
        }
    }

    private InspectedMember Convert(DecomposedMember member, string pathStep, ObjectType type, InspectedSource<TDocument> owner, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        var declaration = catalog.Describe(member, type);

        if (member is { State: EngineState.Failed or EngineState.Disabled, Value.RawValue: Exception exception })
        {
            return transactions.IsTransactionRequired(exception)
                ? declaration with { State = MemberState.Deferred }
                : declaration with { State = MemberState.Failed, Exception = exception.ToMemberException() };
        }

        if (member.Value.RawValue is IEnumerable<IVariant> variants && variants.Any(variant => variant.Exception is { } variantException && transactions.IsTransactionRequired(variantException)))
        {
            return declaration with { State = MemberState.Deferred };
        }

        if (member.State is not EngineState.Evaluated)
        {
            return declaration with { State = MemberCatalog.GetDeclaredState(member) };
        }

        var isCalled = declaration.Kind is not MemberKind.Event;

        try
        {
            return declaration with
            {
                State = MemberState.Evaluated,
                Value = converter.Convert(member.Value, member.MemberInfo, pathStep, owner, format, batch),
                ComputationMilliseconds = isCalled ? member.ComputationTime : null,
                AllocatedBytes = isCalled ? member.AllocatedBytes : null
            };
        }
        catch (Exception conversionException)
        {
            // Revit calculates the items of some collections during their enumeration
            return declaration with { State = MemberState.Failed, Exception = conversionException.ToMemberException() };
        }
    }

    private InspectedMember ReadParameter(object parameter, InspectedSource<TDocument> owner, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        var declaration = elementParameters.Describe(parameter, owner.Value);

        try
        {
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread();
            var start = timeProvider.GetTimestamp();
            composer.Wait(declaration.Name);
            var value = elementParameters.Read(parameter, format.Units);
            var computationTime = timeProvider.GetElapsedTime(start).TotalMilliseconds;
            allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBytes;

            return declaration with
            {
                State = MemberState.Evaluated,
                Value = value as InspectedValue ?? converter.Convert(composer.ReadValue(value, owner.Document), member: null, CreateParameterStep(declaration, owner.Value), owner, format, batch),
                ComputationMilliseconds = computationTime,
                AllocatedBytes = allocatedBytes
            };
        }
        catch (Exception exception)
        {
            return declaration with { State = MemberState.Failed, Exception = exception.ToMemberException() };
        }
    }

    /// <summary>
    ///     Creates the text that leads from an element or from a collection to the object that a parameter contains, for example to a category.
    /// </summary>
    /// <remarks>The path of a collection already contains the member that returned the parameters. The path of a parameter opens the parameter.</remarks>
    private string CreateParameterStep(InspectedMember parameter, object owner)
    {
        var path = InspectionPath.CreateMemberPath(parameter);

        var step = owner is IEnumerable && elements.GetElementId(owner) is null ? path[path.IndexOf('[')..] : $".{path}";

        return $"{step}.AsElementId()";
    }

    private InspectedMember CreatePendingMember(ObjectType type, IReadOnlyList<InspectedMember> parameters, IReadOnlyList<PathStep> path)
    {
        if (PathStep.FindParameterKey(path) is { } key)
        {
            var parameterPath = InspectionPath.CreateParameterPath(key);
            var parameter = path.Count > 2 ? null
                : parameters.FirstOrDefault(parameter => InspectionPath.CreateMemberPath(parameter) == parameterPath)
                  ?? parameters.Where(parameter => parameter.Name == key).OrderBy(static parameter => parameter.BuiltInParameter is not null).FirstOrDefault();

            return parameter ?? CreateUnknownMember(typeof(object), key) with { Kind = MemberKind.Parameter };
        }

        var name = path[^1].ToString();

        return (path.Count == 1 ? catalog.FindMember(type, name) : null) ?? CreateUnknownMember(typeof(object), name);
    }

    private static InspectedMember CreateMissingMember(ObjectType type, PathStep step)
    {
        return CreateUnknownMember(type.VisibleType, step.ToString()) with
        {
            State = MemberState.Failed,
            Exception = new MissingMemberException($"The type '{type.Name}' does not contain the member '{step}'.").ToMemberException()
        };
    }

    private static InspectedMember CreateUnknownMember(Type declaringType, string name)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = name,
            DeclaringType = declaringType.ToString(),
            ReturnType = typeof(object).ToString(),
            CanWrite = false,
            State = MemberState.Pending
        };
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
