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
using RevitLookup.Backend.Inspection;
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
/// <remarks>The step with the transaction also creates the response. A client repeats a request after a timeout, and a dialog of Revit between two steps would run the transaction twice.</remarks>
internal sealed class RevitEditing<TDocument> : IEditing where TDocument : class
{
    private readonly MemberReader<TDocument> _memberReader;
    private readonly MemberWriter<TDocument> _memberWriter;
    private readonly IRevitModel<TDocument> _model;
    private readonly OpenObjects<TDocument> _objects;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitEditing{TDocument}" /> class.
    /// </summary>
    /// <param name="objects">The open objects of the client.</param>
    /// <param name="timeProvider">The clock that measures the members.</param>
    public RevitEditing(OpenObjects<TDocument> objects, TimeProvider timeProvider)
    {
        _objects = objects;
        _model = objects.Model;
        _memberWriter = new MemberWriter<TDocument>(objects);
        _memberReader = new MemberReader<TDocument>(objects.Model, objects.Composer, objects.Registry, objects.Catalog, timeProvider);
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">The objects belong to several documents, or Revit rejected one value.</exception>
    public Task<WriteMembersResult> WriteAsync(WriteMembersRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync([..request.Changes.Select(static change => change.ObjectId)], batch => Write(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">An object isn't an element, the elements belong to several documents, or Revit rejected the deletion.</exception>
    public Task<DeleteElementsResult> DeleteAsync(DeleteElementsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(request.ObjectIds, _ => Delete(request), cancellationToken);
    }

    private IEnumerable<WriteMembersResult?> Write(WriteMembersRequest request, ObjectBatch<TDocument> batch)
    {
        var assignments = new List<MemberAssignment<TDocument>>(request.Changes.Count);

        foreach (var step in request.Changes.SelectMany(_memberWriter.Find))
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
            var source = _objects.Registry.Resolve(objectId);
            sources.Add(source);
            elementIds.Add(_model.GetElementId(source.Value) ?? throw new ContractException(new NotFoundError { MissingPart = objectId }));
            yield return null;
        }

        var name = sources is [var element] ? $"Delete {_model.GetElementName(element.Value)}" : "Delete Selection";
        var deletedCount = 0;
        var warnings = Commit(sources, name, document => deletedCount = _model.DeleteElements(document, elementIds));

        yield return new DeleteElementsResult { DeletedCount = deletedCount, Warnings = warnings };
    }

    private IReadOnlyList<string> Commit(IReadOnlyList<InspectedSource<TDocument>> sources, string name, Action<TDocument> change)
    {
        foreach (var source in sources)
        {
            _model.EnsureExists(source);
        }

        var documents = sources.Select(static source => source.Document).Distinct().ToArray();

        return documents switch
        {
            [] => [],
            [{ } document] => _model.RunInTransaction(document, name, () => Run(document, change)),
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
            .Select(readRequest => _memberReader.Read(readRequest, batch).Last()!.Objects[0])
            .ToArray();
    }
}
