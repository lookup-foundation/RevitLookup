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

#if NET
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Reads the objects that a script prints with <c>Dump</c>.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The objects of the client that started the script.</param>
/// <param name="memberReader">The reader of the members.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="maxItemCount">The maximum number of items of a collection.</param>
/// <param name="maxTextLength">The maximum number of characters in a text if the script selects no members.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ObjectDumper<TDocument>(OpenObjects<TDocument> objects, MemberReader<TDocument> memberReader, IRevitDocuments<TDocument> documents, IRevitObjects<TDocument> revitObjects, ObjectPaths<TDocument> paths, int maxItemCount, int maxTextLength) where TDocument : class
{
    private readonly MemberReader<TDocument> _memberReader = memberReader.WithEmptyCatalog();

    /// <summary>
    ///     Reads an object and its members.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="memberPaths">The paths of the members, or an empty list for the first members of the object.</param>
    /// <returns>The object. If the script selects members of a collection, the result contains the first items.</returns>
    /// <exception cref="ArgumentException">The value or its items don't have one of the members.</exception>
    public ObjectOutput Read(object? value, IReadOnlyList<string> memberPaths)
    {
        var batch = objects.CreateBatch();

        try
        {
            return Read(value, memberPaths, batch);
        }
        catch (ContractException exception) when (exception.Error is NotFoundError)
        {
            throw new ArgumentException(exception.Message);
        }
        finally
        {
            batch.Release();
        }
    }

    private ObjectOutput Read(object? value, IReadOnlyList<string> memberPaths, ObjectBatch<TDocument> batch)
    {
        var format = new ValueFormat(maxItemCount, memberPaths.Count > 0 ? int.MaxValue : maxTextLength, QuantityUnitSystem.Project);
        var source = CreateSource(value ?? objects.NullItem);
        var convertedValue = objects.Converter.Convert(objects.Composer.ReadValue(value, source.Document), member: null, step: string.Empty, source, format, batch);

        if (memberPaths.Count == 0)
        {
            return new ObjectOutput { Value = convertedValue, Objects = convertedValue is ObjectValue ? ReadMembers([source], memberPaths: null, format, batch) : [] };
        }

        var sources = convertedValue switch
        {
            _ when convertedValue is ObjectValue or ImageValue || convertedValue.CanOpenByPath => [source],
            CollectionValue collection => GetItems(collection, batch),
            _ => throw new ArgumentException($"'{convertedValue.Text}' is a single value.")
        };

        return new ObjectOutput { Value = convertedValue, MemberPaths = memberPaths, Objects = ReadMembers(sources, memberPaths, format, batch) };
    }

    private InspectedSource<TDocument> CreateSource(object value)
    {
        return new InspectedSource<TDocument>(value, revitObjects.GetDocument(value) ?? documents.ActiveDocument, paths.GetStart(value) ?? string.Empty);
    }

    private List<InspectedSource<TDocument>> GetItems(CollectionValue collection, ObjectBatch<TDocument> batch)
    {
        var source = batch.Resolve(collection.ObjectId);
        var items = source.Items ?? objects.Converter.GetItems(source);

        return [..objects.CreateItems(items.Take(maxItemCount), source).Where(item => revitObjects.IsValid(item.Value))];
    }

    private DumpedObject[] ReadMembers(List<InspectedSource<TDocument>> sources, IReadOnlyList<string>? memberPaths, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        var steps = _memberReader.Read(new ReadMembersRequest
        {
            ObjectIds = [..sources.Select(batch.Add)],
            MemberPaths = memberPaths,
            MaxItemCount = format.MaxItemCount,
            MaxTextLength = format.MaxTextLength,
            Units = format.Units,
            TimeLimitMilliseconds = int.MaxValue
        }, batch);

        var results = steps.Last()!.Objects;

        for (var i = 0; i < memberPaths?.Count && results.Count > 0; i++)
        {
            if (results.All(result => result.Members[i].Exception?.Type == typeof(MissingMemberException).FullName))
            {
                throw new ArgumentException(results[0].Members[i].Exception!.Message);
            }
        }

        return
        [
            ..sources.Zip(results, (source, result) => new DumpedObject
            {
                Path = paths.GetStart(source.Value),
                Members = memberPaths is null ? [..result.Members.Take(maxItemCount)] : result.Members,
                MemberCount = result.Members.Count
            })
        ];
    }
}
#endif
