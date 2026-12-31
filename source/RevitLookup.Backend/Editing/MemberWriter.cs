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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Editing;

/// <summary>
///     Finds the parameters and the properties that a person changes and converts the texts of their new values.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="parameters">The parameters of the elements.</param>
/// <param name="argumentParser">The parser of the new values.</param>
/// <remarks>Only the Revit thread runs the steps.</remarks>
internal sealed class MemberWriter<TDocument>(OpenObjects<TDocument> objects, IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements, ObjectPaths<TDocument> paths, ElementParameters<TDocument> parameters, ArgumentParser<TDocument> argumentParser) where TDocument : class
{
    /// <summary>
    ///     Finds the member of a change.
    /// </summary>
    /// <param name="change">The object, the path, and the text of the new value.</param>
    /// <returns>The steps. The last one returns the assignment.</returns>
    /// <exception cref="ContractException">The path has no member, the member is read-only, or its type accepts another text.</exception>
    public IEnumerable<MemberAssignment<TDocument>?> Find(MemberChange change)
    {
        var source = objects.Registry.Resolve(change.ObjectId);
        var path = PathStep.Parse(change.MemberPath);
        var parameterKey = PathStep.FindParameterKey(path);
        var members = new MemberList<TDocument>(objects.Composer, source);
        var reader = new PathReader<TDocument>(revitObjects, elements, paths, objects.Composer, members, [..path.Take(path.Count - (parameterKey is null ? 1 : 2))]);

        while (reader.ReadNext())
        {
            yield return null;
            objects.Registry.EnsureExists(source);
        }

        if (reader.MissingStep is { } missingStep)
        {
            throw CreateMissingException(missingStep);
        }

        yield return parameterKey is null
            ? CreateMemberAssignment(reader.Source, path[^1], change.Value)
            : CreateParameterAssignment(reader.Source, path[^1], parameterKey, change.Value);
    }

    private MemberAssignment<TDocument> CreateParameterAssignment(InspectedSource<TDocument> owner, PathStep step, string key, string text)
    {
        var parameter = parameters.FindParameter(owner.Value, key) ?? throw CreateMissingException(step);
        var declaration = parameters.Describe(parameter, owner.Value);

        if (!declaration.CanWrite)
        {
            throw CreateReadOnlyException(declaration.Name);
        }

        return new MemberAssignment<TDocument>(owner, declaration.Name, () =>
        {
            if (!parameters.TryWrite(parameter, text, out var reason))
            {
                throw RejectedChange.CreateException(reason ?? RejectedChange.DescribeInvalidValue(text, declaration.Name));
            }
        });
    }

    private MemberAssignment<TDocument> CreateMemberAssignment(InspectedSource<TDocument> owner, PathStep step, string text)
    {
        var member = new MemberList<TDocument>(objects.Composer, owner).Find(step.ToString()) ?? throw CreateMissingException(step);
        var declaration = objects.Catalog.Describe(member, owner.Type);

        return member.MemberInfo switch
        {
            PropertyInfo property when declaration.CanWrite => Create(property.PropertyType, value => property.SetValue(owner.Value, value)),
            FieldInfo field when declaration.CanWrite => Create(field.FieldType, value => field.SetValue(owner.Value, value)),
            _ => throw CreateReadOnlyException(declaration.Name)
        };

        MemberAssignment<TDocument> Create(Type type, Action<object?> write)
        {
            return argumentParser.TryParse(text, type, owner.Document, out var value)
                ? new MemberAssignment<TDocument>(owner, declaration.Name, () => write.Invoke(value))
                : throw RejectedChange.CreateException(RejectedChange.DescribeInvalidValue(text, declaration.Name));
        }
    }

    private static ContractException CreateMissingException(PathStep step)
    {
        return new ContractException(new NotFoundError { MissingPart = step.ToString() });
    }

    private static ContractException CreateReadOnlyException(string name)
    {
        return RejectedChange.CreateException($"\"{name}\" is read-only.");
    }
}
