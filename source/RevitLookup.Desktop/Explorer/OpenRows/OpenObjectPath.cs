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

using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer.OpenRows;

/// <summary>
///     Represents the objects that the section shows and the path to them.
/// </summary>
/// <param name="reader">The requests of the descriptions.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <remarks>The path owns the objects that the section shows and releases them when other objects replace them.</remarks>
internal sealed partial class OpenObjectPath([FromKeyedServices] ExplorerReader reader, OpenObjects openObjects) : ObservableObject, IDisposable
{
    private readonly RequestCancellation _cancellation = new();

    /// <summary>
    ///     The last branch whose objects the section opened, or <see langword="null" />.
    /// </summary>
    private ExplorerBranch? _branch;

    /// <summary>
    ///     The identifiers in <see cref="ObjectIds" /> that the path releases.
    /// </summary>
    private IReadOnlyList<string> _retainedIds = [];

    /// <summary>
    ///     Gets the identifiers of the objects on each step. The last step contains <see cref="ObjectIds" />.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> Steps { get; private set; } = [];

    /// <summary>
    ///     Gets the identifiers of the objects that the section shows.
    /// </summary>
    /// <remarks>The list is empty if only groups are selected. A change of the grouping or of the search preserves the objects.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<string> ObjectIds { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the descriptions of the objects that the section shows.
    /// </summary>
    /// <remarks>The descriptions change after <see cref="ObjectIds" />, when Revit returns them. The list excludes the deleted objects.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<InspectedObject> SelectedObjects { get; set; } = [];

    /// <summary>
    ///     Gets the branch whose objects are open, or <see langword="null" /> if the open objects have separate rows.
    /// </summary>
    public ExplorerBranch? Branch => FindBranch(ObjectIds);

    /// <summary>
    ///     Gets a value indicating whether the section finds a deletion and a return of the objects after a change of the model.
    /// </summary>
    /// <remarks>One request describes the objects. A larger set and a branch show the changes after a refresh.</remarks>
    public bool IsObserved => Branch is null && ObjectIds.Count <= ExplorerReader.PageSize;

    /// <summary>
    ///     Gets a value indicating whether <see cref="SelectedObjects" /> describes <see cref="ObjectIds" />.
    /// </summary>
    public bool HasDescriptions => ObjectIds.SequenceEqual(SelectedObjects.Select(selectedObject => selectedObject.ObjectId));

    /// <summary>
    ///     Gets the token that <see cref="CancelRequests" /> cancels.
    /// </summary>
    public CancellationToken RequestToken => _cancellation.Token;

    /// <summary>
    ///     Replaces the open objects with the objects of a path.
    /// </summary>
    /// <param name="steps">The identifiers of the objects on each step, or an empty list to close the objects.</param>
    public void Open(IReadOnlyList<IReadOnlyList<string>> steps)
    {
        Steps = steps;
        ObjectIds = steps.LastOrDefault() ?? [];
    }

    /// <summary>
    ///     Records the branch whose objects the section opens next.
    /// </summary>
    /// <param name="branch">The branch.</param>
    public void Remember(ExplorerBranch branch)
    {
        _branch = branch;
    }

    /// <summary>
    ///     Copies the branch of another window.
    /// </summary>
    /// <param name="source">The path of the other window.</param>
    public void CopyBranch(OpenObjectPath source)
    {
        _branch = source._branch;
    }

    /// <summary>
    ///     Finds the branch that contains the objects of a step.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects, the same instance as in the branch.</param>
    /// <returns>The branch, or <see langword="null" /> if the objects have separate rows.</returns>
    public ExplorerBranch? FindBranch(IReadOnlyList<string> objectIds)
    {
        return _branch is { } branch && ReferenceEquals(branch.ObjectIds, objectIds) ? branch : null;
    }

    /// <summary>
    ///     Cancels the requests for the open objects before other objects replace them.
    /// </summary>
    public void CancelRequests()
    {
        _cancellation.Restart();
    }

    /// <summary>
    ///     Reads the descriptions of objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the objects that Revit can read in the order of the identifiers.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> ReadObjectsAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        var objects = await reader.DescribeAsync(objectIds, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        return objects;
    }

    /// <summary>
    ///     Reads the descriptions of the objects that the section shows, if it doesn't have them.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the objects, or an empty list for the objects of a branch.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> ReadSelectedObjectsAsync(CancellationToken cancellationToken)
    {
        if (Branch is not null)
        {
            return [];
        }

        return HasDescriptions ? SelectedObjects : await ReadObjectsAsync(ObjectIds, cancellationToken);
    }

    /// <summary>
    ///     Determines whether the model contains one of the open objects.
    /// </summary>
    /// <param name="grouping">The property that groups the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result is <see langword="false" /> if Revit deleted all open objects; otherwise, <see langword="true" />.
    /// </returns>
    public async Task<bool> HasRemainingObjectsAsync(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        if (Branch is { } branch)
        {
            foreach (var rowId in branch.RowIds)
            {
                if (await reader.HasChildrenAsync(rowId, cancellationToken))
                {
                    return true;
                }
            }

            return false;
        }

        return (await reader.FindBranchesAsync(ObjectIds, grouping, cancellationToken)).Any(static branch => branch.Rows.Count > 0) || (await ReadObjectsAsync([..ObjectIds.Take(1)], cancellationToken)).Count > 0;
    }

    /// <summary>
    ///     Determines whether Revit deleted or returned an open object after the last description.
    /// </summary>
    /// <param name="grouping">The property that groups the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result is <see langword="true" /> if <see cref="SelectedObjects" /> differs from the model; otherwise, <see langword="false" />.
    /// </returns>
    public async Task<bool> HasOtherObjectsAsync(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        string[] knownIds = [..SelectedObjects.Select(selectedObject => selectedObject.ObjectId)];
        string[] deletedIds = [..ObjectIds.Except(knownIds)];

        if (knownIds.Length > 0 && (await ReadObjectsAsync(knownIds, cancellationToken)).Count < knownIds.Length)
        {
            return true;
        }

        return deletedIds.Length > 0 && (await reader.FindBranchesAsync(deletedIds, grouping, cancellationToken)).Any(static branch => branch.Rows.Count > 0);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _cancellation.Dispose();
        openObjects.Release(_retainedIds);
    }

    partial void OnObjectIdsChanged(IReadOnlyList<string> value)
    {
        var retainedIds = openObjects.Retain(value);
        openObjects.Release(_retainedIds);
        _retainedIds = retainedIds;
    }
}
