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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using EngineState = LookupEngine.Abstractions.Enums.MemberState;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Reads the values of the members of objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="objectPaths">The paths of the objects.</param>
/// <param name="elementParameters">The parameters of the objects.</param>
/// <param name="composer">The reader of the objects.</param>
/// <param name="converter">The converter of the values.</param>
/// <param name="registry">The open objects.</param>
/// <param name="catalog">The declared members of the types.</param>
/// <param name="timeProvider">The clock of the time limit.</param>
/// <remarks>Only the Revit thread runs the steps.</remarks>
internal sealed class MemberReader<TDocument>(IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements, ObjectPaths<TDocument> objectPaths, ElementParameters<TDocument> elementParameters, ObjectComposer<TDocument> composer, ValueConverter<TDocument> converter, ObjectRegistry<TDocument> registry, MemberCatalog catalog, TimeProvider timeProvider) where TDocument : class
{
    /// <summary>
    ///     Creates a reader with an empty catalog.
    /// </summary>
    /// <returns>The reader, which adds no type to the catalog of this one.</returns>
    /// <remarks>A catalog prevents the unload of its types, for example of the types that a script declares.</remarks>
    public MemberReader<TDocument> WithEmptyCatalog()
    {
        return new MemberReader<TDocument>(revitObjects, elements, objectPaths, elementParameters, composer, converter, registry, catalog.CreateEmpty(), timeProvider);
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
        var timeLimit = new TimeLimit(timeProvider, TimeSpan.FromMilliseconds(request.TimeLimitMilliseconds));
        var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, request.Units);
        var paths = request.MemberPaths?.Select(PathStep.Parse).ToList();
        var objects = new List<InspectedMembers>(request.ObjectIds.Count);

        foreach (var objectId in request.ObjectIds)
        {
            var members = new List<InspectedMember>();
            objects.Add(new InspectedMembers { ObjectId = objectId, Members = members });

            if (timeLimit.IsReached)
            {
                members.AddRange(CreatePendingMembers(objectId, paths));
                yield return null;
                continue;
            }

            var source = batch.Resolve(objectId);

            if (source.Exception is { } exception)
            {
                members.AddRange(CreateFailedMembers(exception, paths));
                yield return null;
                continue;
            }

            var steps = paths is null ? ReadMembers(source, format, timeLimit, batch) : ReadPaths(objectId, source, paths, format, timeLimit, batch);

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
    }

    private IEnumerable<InspectedMember?> ReadMembers(InspectedSource<TDocument> source, ValueFormat format, TimeLimit timeLimit, ObjectBatch<TDocument> batch)
    {
        var type = source.Type;

        foreach (var member in new MemberList<TDocument>(composer, source).Members)
        {
            if (member.State is EngineState.Pending && !timeLimit.IsReached)
            {
                composer.Evaluate(member);
                timeLimit.IsMemberRead = true;
            }

            yield return converter.ConvertMember(member, catalog.Describe(member, type), member.PathStep, source, format, batch);
        }

        foreach (var parameter in elementParameters.GetParameters(source.Value))
        {
            if (timeLimit.IsReached)
            {
                yield return elementParameters.Describe(parameter, source.Value);
                continue;
            }

            timeLimit.IsMemberRead = true;
            yield return ReadParameter(parameter, source, format, batch);
        }
    }

    private IEnumerable<InspectedMember?> ReadPaths(string objectId, InspectedSource<TDocument> source, List<IReadOnlyList<PathStep>> paths, ValueFormat format, TimeLimit timeLimit, ObjectBatch<TDocument> batch)
    {
        var type = source.Type;
        var members = new MemberList<TDocument>(composer, source);

        foreach (var path in paths)
        {
            if (timeLimit.IsReached)
            {
                yield return CreatePendingMember(type, registry.GetParameters(objectId), path);
                continue;
            }

            foreach (var member in ReadPath(path, members, format, batch))
            {
                yield return member;
            }

            timeLimit.IsMemberRead = true;
        }
    }

    private IEnumerable<InspectedMember?> ReadPath(IReadOnlyList<PathStep> path, MemberList<TDocument> members, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        var parameterKey = PathStep.FindParameterKey(path);
        var reader = CreatePathReader(members, parameterKey is null ? path : [..path.Take(path.Count - 2)]);

        foreach (var _ in reader.ReadToEnd())
        {
            yield return null;
        }

        if (parameterKey is not null && reader.MissingStep is null)
        {
            if (elementParameters.FindParameter(reader.Source.Value, parameterKey) is { } parameter)
            {
                yield return ReadParameter(parameter, reader.Source, format, batch);
                yield break;
            }

            reader = CreatePathReader(members, path);

            foreach (var _ in reader.ReadToEnd())
            {
                yield return null;
            }
        }

        yield return reader.Member is { } member
            ? converter.ConvertMember(member, catalog.Describe(member, reader.Owner.Type), reader.StepText, reader.Owner, format, batch)
            : CreateMissingMember(reader.Owner.Type, reader.MissingStep!);
    }

    private PathReader<TDocument> CreatePathReader(MemberList<TDocument> members, IReadOnlyList<PathStep> steps)
    {
        return new PathReader<TDocument>(revitObjects, elements, objectPaths, composer, members, steps);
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
            return declaration with { State = MemberState.Failed, Exception = exception.ToMemberExceptionInfo() };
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

    private IEnumerable<InspectedMember> CreatePendingMembers(string objectId, List<IReadOnlyList<PathStep>>? paths)
    {
        var type = registry.GetObjectType(objectId);
        var parameters = registry.GetParameters(objectId);

        return paths?.Select(path => CreatePendingMember(type, parameters, path)) ?? catalog.GetMembers(type, new MemberFilter()).Concat(parameters);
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

    private static IEnumerable<InspectedMember> CreateFailedMembers(Exception exception, List<IReadOnlyList<PathStep>>? paths)
    {
        return paths?.Select(path => CreateUnknownMember(typeof(object), path[^1].ToString()) with { State = MemberState.Failed, Exception = exception.ToMemberExceptionInfo() }) ?? [];
    }

    private static InspectedMember CreateMissingMember(ObjectType type, PathStep step)
    {
        return CreateUnknownMember(type.VisibleType, step.ToString()) with
        {
            State = MemberState.Failed,
            Exception = new MissingMemberException($"The type '{type.Name}' does not contain the member '{step}'.").ToMemberExceptionInfo()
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
}
