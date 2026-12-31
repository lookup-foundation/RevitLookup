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
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Editing;

/// <summary>
///     Changes the documents of this Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="memberReader">The reader of the changed members.</param>
/// <param name="memberWriter">The finder of the changed members.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="transactions">The transactions of the documents.</param>
/// <remarks>The step with the transaction also creates the response. A client repeats a request after a timeout, and a dialog of Revit between two steps would run the transaction twice.</remarks>
internal sealed class RevitEditing<TDocument>(OpenObjects<TDocument> objects, MemberReader<TDocument> memberReader, MemberWriter<TDocument> memberWriter, IRevitElements<TDocument> elements, IRevitTransactions<TDocument> transactions) : IEditing where TDocument : class
{
    /// <inheritdoc />
    /// <exception cref="ContractException">The objects belong to several documents, or Revit rejected one value.</exception>
    public Task<WriteMembersResult> WriteAsync(WriteMembersRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([..request.Changes.Select(static change => change.ObjectId)], batch => Write(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">An object isn't an element, the elements belong to several documents, or Revit rejected the deletion.</exception>
    public Task<DeleteElementsResult> DeleteAsync(DeleteElementsRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync(request.ObjectIds, _ => Delete(request), cancellationToken);
    }

    private IEnumerable<WriteMembersResult?> Write(WriteMembersRequest request, ObjectBatch<TDocument> batch)
    {
        var assignments = new List<MemberAssignment<TDocument>>(request.Changes.Count);

        foreach (var step in request.Changes.SelectMany(memberWriter.Find))
        {
            if (step is not null)
            {
                assignments.Add(step);
            }

            yield return null;
        }

        var name = $"Edit {string.Join(", ", assignments.Select(static assignment => assignment.Name).Distinct())}";
        var warnings = Commit(assignments.ConvertAll(static assignment => assignment.Owner), name, _ => assignments.ForEach(static assignment => assignment.Write.Invoke()));

        yield return new WriteMembersResult { Objects = Read(request, batch), Warnings = warnings };
    }

    private IEnumerable<DeleteElementsResult?> Delete(DeleteElementsRequest request)
    {
        var sources = new List<InspectedSource<TDocument>>(request.ObjectIds.Count);
        var elementIds = new HashSet<long>();

        foreach (var objectId in request.ObjectIds)
        {
            var source = objects.Registry.Resolve(objectId);
            sources.Add(source);
            elementIds.Add(elements.GetElementId(source.Value) ?? throw new ContractException(new NotFoundError { MissingPart = objectId }));
            yield return null;
        }

        var name = sources is [var element] ? $"Delete {elements.GetElementName(element.Value)}" : "Delete Selection";
        var deletedCount = 0;
        var warnings = Commit(sources, name, document => deletedCount = elements.DeleteElements(document, elementIds));

        yield return new DeleteElementsResult { DeletedCount = deletedCount, Warnings = warnings };
    }

    private IReadOnlyList<string> Commit(IReadOnlyList<InspectedSource<TDocument>> sources, string name, Action<TDocument> change)
    {
        foreach (var source in sources)
        {
            objects.Registry.EnsureExists(source);
        }

        var documents = sources.Select(static source => source.Document).Distinct().ToArray();

        return documents switch
        {
            [] => [],
            [{ } document] => transactions.RunInTransaction(document, name, () => Run(document, change)),
            [null] => throw new ContractException(new DocumentClosedError()),
            _ => throw RejectedChange.CreateException("The objects belong to different documents. Change the objects of one document at a time.")
        };
    }

    private static bool Run(TDocument document, Action<TDocument> change)
    {
        try
        {
            change.Invoke(document);

            return true;
        }
        catch (TargetInvocationException exception)
        {
            throw RejectedChange.CreateException((exception.InnerException ?? exception).Message);
        }
        catch (Exception exception) when (exception is not ContractException)
        {
            throw RejectedChange.CreateException(exception.Message);
        }
    }

    private InspectedMembers[] Read(WriteMembersRequest request, ObjectBatch<TDocument> batch)
    {
        return request.Changes
            .GroupBy(static change => change.ObjectId, static change => change.MemberPath)
            .Select(paths => new ReadMembersRequest
            {
                ObjectIds = [paths.Key],
                MemberPaths = [..paths],
                MaxItemCount = request.MaxItemCount,
                MaxTextLength = request.MaxTextLength,
                TimeLimitMilliseconds = int.MaxValue
            })
            .Select(readRequest => memberReader.Read(readRequest, batch).Last()!.Objects[0])
            .ToArray();
    }
}
