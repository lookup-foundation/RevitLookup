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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Tests.Revit;

internal sealed class EmulatedConnection : IDisposable
{
    private EmulatedConnection(EmulatedAddin addin, AddinClient client)
    {
        Addin = addin;
        Client = client;
    }

    public EmulatedAddin Addin { get; }

    public AddinClient Client { get; }

    public static async Task<EmulatedConnection> OpenAsync(CancellationToken cancellationToken, int revitVersion = 2027)
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero));
        var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, timeProvider, NullLoggerFactory.Instance);
        var client = AddinClient.Open(addin.Connect(), NullLogger.Instance);
        await client.InitializeAsync(cancellationToken);

        return new EmulatedConnection(addin, client);
    }

    public Task<InspectedObject> OpenAsync(string path, CancellationToken cancellationToken)
    {
        return Client.Inspection.OpenAsync(new OpenObjectRequest { Path = path }, cancellationToken);
    }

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

    public async Task<IReadOnlyList<TreeRow>> GetChildrenAsync(TreeRow row, CancellationToken cancellationToken)
    {
        var children = await Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = row.RowId, Skip = 0, Take = int.MaxValue }, cancellationToken);

        return children.Rows;
    }

    public void Dispose()
    {
        Client.Dispose();
        Addin.Dispose();
    }
}
