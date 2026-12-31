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

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Tests;

/// <summary>
///     Represents a client that is connected to an emulated add-in in the process of the test.
/// </summary>
internal sealed class EmulatedConnection : IDisposable
{
    private EmulatedConnection(EmulatedAddin addin, AddinClient client, FakeTimeProvider timeProvider)
    {
        Addin = addin;
        Client = client;
        TimeProvider = timeProvider;
    }

    /// <summary>
    ///     Gets the emulated add-in.
    /// </summary>
    public EmulatedAddin Addin { get; }

    /// <summary>
    ///     Gets the client after its handshake.
    /// </summary>
    public AddinClient Client { get; }

    /// <summary>
    ///     Gets the clock of the add-in.
    /// </summary>
    public FakeTimeProvider TimeProvider { get; }

    /// <summary>
    ///     Connects a client to a new add-in.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="modelSize">The size of the document.</param>
    /// <param name="clock">The clock of the emulated Revit, or <see langword="null" /> for <see cref="TimeProvider" />.</param>
    /// <returns>
    ///     A task that represents the asynchronous connection.
    ///     The task result contains the connection.
    /// </returns>
    public static async Task<EmulatedConnection> OpenAsync(CancellationToken cancellationToken, int revitVersion = 2027, ModelSize modelSize = ModelSize.Medium, TimeProvider? clock = null)
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero));
        var addin = new EmulatedAddin(revitVersion, modelSize, clock ?? timeProvider, NullLoggerFactory.Instance);
        var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);
        await client.InitializeAsync(cancellationToken);

        return new EmulatedConnection(addin, client, timeProvider);
    }

    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the description of the object.
    /// </returns>
    public Task<InspectedObject> OpenAsync(string path, CancellationToken cancellationToken)
    {
        return Client.Inspection.OpenAsync(new OpenObjectRequest { Path = path }, cancellationToken);
    }

    /// <summary>
    ///     Waits until the add-in has a request that waits for the clock, a dialog, or a command.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task WaitForRequestAsync(CancellationToken cancellationToken)
    {
        while (!Addin.IsWaiting(requestCount: 1))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }

    /// <summary>
    ///     Reads the members of an object without a time limit.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="memberPaths">The paths of the members, or <see langword="null" /> for all members of the default filter.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the members.
    /// </returns>
    public async Task<IReadOnlyList<InspectedMember>> ReadAsync(string objectId, CancellationToken cancellationToken, params string[]? memberPaths)
    {
        var result = await Client.Inspection.ReadMembersAsync(new ReadMembersRequest
        {
            ObjectIds = [objectId],
            MemberPaths = memberPaths is { Length: > 0 } ? memberPaths : null,
            MaxItemCount = 5,
            MaxTextLength = 200,
            TimeLimitMilliseconds = int.MaxValue
        }, cancellationToken);

        return result.Objects[0].Members;
    }

    /// <summary>
    ///     Reads the active view and the groups of a document.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="documentIndex">The number of the documents before the document.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the rows.
    /// </returns>
    public async Task<IReadOnlyList<TreeRow>> GetGroupsAsync(CancellationToken cancellationToken, TreeGrouping grouping = TreeGrouping.Category, int documentIndex = 0)
    {
        var roots = await Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, cancellationToken);

        return await GetChildrenAsync(roots.Rows[documentIndex], cancellationToken);
    }

    /// <summary>
    ///     Reads all children of a row.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the rows.
    /// </returns>
    public async Task<IReadOnlyList<TreeRow>> GetChildrenAsync(TreeRow row, CancellationToken cancellationToken)
    {
        var children = await Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = row.RowId, Skip = 0, Take = int.MaxValue }, cancellationToken);

        return children.Rows;
    }

    /// <summary>
    ///     Reads all children of a branch with a name.
    /// </summary>
    /// <param name="name">The name of the group in the document, or the name of a row on the first level.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the rows.
    /// </returns>
    public async Task<IReadOnlyList<TreeRow>> GetChildrenAsync(string name, CancellationToken cancellationToken)
    {
        var roots = await Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        var groups = await GetGroupsAsync(cancellationToken);

        return await GetChildrenAsync(roots.Rows.Concat(groups).Single(row => row.Name == name && row.ChildCount > 0), cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Client.Dispose();
        Addin.Dispose();
    }
}
