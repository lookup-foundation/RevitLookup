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

using System.Globalization;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Editing;

/// <summary>
///     Changes the document of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
/// <param name="reader">The reader of the objects.</param>
internal sealed class EmulatedEditing(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader) : IEditing
{
    /// <inheritdoc />
    public Task<WriteMembersResult> WriteAsync(WriteMembersRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var assignments = request.Changes.Select(CreateAssignment).ToArray();
            var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, UnitSystem.Project);

            EnsureSameDocument(assignments.Select(static assignment => assignment.Owner.Document));

            revit.Commit(() =>
            {
                var restorations = assignments.Select(static assignment => assignment.Apply()).Reverse().ToArray();

                return new ModelTransaction
                {
                    Name = $"Edit {string.Join(", ", assignments.Select(static assignment => assignment.Member.Declaration.Name).Distinct())}",
                    ModifiedElements = assignments.Select(static assignment => assignment.Owner.Element).OfType<SampleElement>().Distinct().ToArray(),
                    Undo = () => Array.ForEach(restorations, static restore => restore.Invoke())
                };
            });

            return new WriteMembersResult
            {
                Objects = assignments.GroupBy(static assignment => assignment.Target.Id).Select(group => new InspectedMembers
                {
                    ObjectId = group.Key,
                    Members = group.Select(assignment => reader.Read(assignment.Owner, assignment.Member, format)).ToArray()
                }).ToArray(),
                Warnings = GetWarnings(assignments)
            };
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<DeleteElementsResult> DeleteAsync(DeleteElementsRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var elements = request.ObjectIds.Select(id => objects.Get(id).Item as SampleElement ?? throw new ContractException(new NotFoundError { MissingPart = id })).ToArray();

            return new DeleteElementsResult { DeletedCount = Delete(revit, elements), Warnings = [] };
        }, cancellationToken);
    }

    /// <summary>
    ///     Deletes elements together with the elements that depend on them.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <param name="elements">The elements.</param>
    /// <returns>The number of the deleted elements.</returns>
    /// <exception cref="ContractException">Revit doesn't permit the deletion of one element.</exception>
    public static int Delete(EmulatedRevit revit, IReadOnlyCollection<SampleElement> elements)
    {
        if (elements.Any(static element => !element.CanBeDeleted))
        {
            throw Rejected("ElementId cannot be deleted.");
        }

        EnsureSameDocument(elements.Select(static element => element.Document));

        return revit.Commit(() =>
        {
            var document = elements.First().Document;
            var deletedElements = document.Delete(elements);

            return new ModelTransaction { Name = elements.Count == 1 ? $"Delete {elements.First().Name}" : "Delete Selection", DeletedElements = deletedElements, Undo = () => document.Restore(deletedElements) };
        }).DeletedElements.Count;
    }

    private static void EnsureSameDocument(IEnumerable<SampleDocument?> documents)
    {
        if (documents.Distinct().Skip(1).Any())
        {
            throw Rejected("The objects belong to different documents. Change the objects of one document at a time.");
        }
    }

    private Assignment CreateAssignment(MemberChange change)
    {
        var target = objects.Get(change.ObjectId);
        var (owner, member) = reader.Find(target, change.MemberPath);

        if (!member.Description.CanWrite || owner.Document is { Link: not null })
        {
            throw Rejected($"\"{member.Declaration.Name}\" is read-only.");
        }

        var value = member.Parameter is { } parameter
            ? parameter.TryParse(change.Value, out var parameterValue) ? parameterValue : null
            : ParseValue(member, change.Value, target.Document);

        return value is { } newValue ? new Assignment(target, owner, member, newValue) : throw Rejected($"\"{change.Value}\" is not a valid value of \"{member.Declaration.Name}\".");
    }

    private static SampleValue? ParseValue(ObjectMember member, string text, SampleDocument? document)
    {
        return member.Declaration.ReturnType switch
        {
            "System.String" => text,
            "System.Boolean" => bool.TryParse(text, out var flag) ? flag : null,
            "System.Int32" or "System.Int64" => long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer) ? integer : null,
            "System.Double" => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null,
            _ when member.Description.Options is { } options => options.Contains(text) ? Enumeration(text) : default(SampleValue?),
            _ => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && document?.FindElement(id) is { } element ? element : null
        };
    }

    private IReadOnlyList<string> GetWarnings(IEnumerable<Assignment> assignments)
    {
        var hasDuplicates = assignments.Any(assignment => assignment.Member.Parameter is { Name: "Mark", ValueText: { Length: > 0 } mark }
                                                          && assignment.Owner.Element is { } element
                                                          && element.Document.GetElements(element.Category.Name).Any(other => other != element && other.Parameters.Any(parameter => parameter.Name == "Mark" && parameter.ValueText == mark)));

        return hasDuplicates ? ["Elements have duplicate \"Mark\" values."] : [];
    }

    private static ContractException Rejected(string message)
    {
        return new ContractException(new RevitRejectedError { Messages = [message] });
    }

    private sealed record Assignment(OpenObject Target, OpenObject Owner, ObjectMember Member, SampleValue Value)
    {
        public Action Apply()
        {
            return Member.Parameter is { } parameter ? parameter.Write(Value) : Owner.Item.Write(Member.Declaration.Name, Value);
        }
    }
}
