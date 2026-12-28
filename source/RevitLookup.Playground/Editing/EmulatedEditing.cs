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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Editing;

/// <summary>
///     Changes the document of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
/// <param name="reader">The reader of the objects.</param>
internal sealed class EmulatedEditing(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader) : IEditing
{
    // The request has no limits for the values, therefore the response contains the whole texts and the identifiers of the collections
    private static readonly ReadLimits Limits = new(0, int.MaxValue);

    /// <inheritdoc />
    public Task<WriteMembersResult> WriteAsync(WriteMembersRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var assignments = request.Changes.Select(CreateAssignment).ToArray();

            revit.Commit(() =>
            {
                foreach (var assignment in assignments)
                {
                    assignment.Apply();
                }

                return new ModelTransaction { Name = "Edit parameters", ModifiedElements = assignments.Select(static assignment => assignment.Owner.Element).OfType<SampleElement>().Distinct().ToArray() };
            });

            return new WriteMembersResult
            {
                Objects = assignments.GroupBy(static assignment => assignment.Target.Id).Select(group => new InspectedMembers
                {
                    ObjectId = group.Key,
                    Members = group.Select(assignment => reader.Read(assignment.Owner, assignment.Member, Limits)).ToArray()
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

        return revit.Commit(() => new ModelTransaction { Name = "Delete Selection", DeletedElements = [..elements.GroupBy(static element => element.Document).SelectMany(static group => group.Key.Delete([..group]))] }).DeletedElements.Count;
    }

    private Assignment CreateAssignment(MemberChange change)
    {
        var target = objects.Get(change.ObjectId);
        var (owner, member) = reader.Find(target, change.MemberPath);

        if (!member.Description.CanWrite)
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
        public void Apply()
        {
            if (Member.Parameter is { } parameter)
            {
                parameter.Value = Value;
            }
            else
            {
                Owner.Item.Write(Member.Declaration.Name, Value);
            }
        }
    }
}
