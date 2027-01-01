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

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ResponseTimeTests
{
    private static readonly int[] DoubledChunkSizes = [1, 2, 4, 8, 16, 32];

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadUnread_BlockedWindowAfterFirstResponse_DoublesChunkSize(bool isSet, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var rows = await CreateRowsAsync(desktop, cancellationToken);
        var inspection = (DirectInspection)desktop.GetService<IInspection>();
        inspection.BlockedTime = 2 * ObjectReader.TimeSlice;

        // Act
        var objectReader = desktop.GetService<ObjectReader>();
        await (isSet
            ? new ComparisonReader(objectReader, _timeProvider) { Comparison = new ObjectComparison(rows.Length) }.ReadMissingAsync(rows, cancellationToken)
            : new ItemReader(objectReader, _timeProvider).ReadMissingAsync(rows, cancellationToken));

        // Assert
        await Assert.That(GetChunkSizes(inspection, rows)).IsEquivalentTo(DoubledChunkSizes, CollectionOrdering.Matching);
    }

    [Test]
    public async Task OpenObject_BlockedWindowAfterResponse_MeasuresTimeUntilResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        ((DirectInspection)desktop.GetService<IInspection>()).BlockedTime = ContentDelays.Replacement;

        // Act
        window.GetMember("WallType").OpenCommand.Execute(null);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.GetService<MemberTimes>().ResponseTime).IsEqualTo(TimeSpan.Zero);
    }

    private static IEnumerable<int> GetChunkSizes(DirectInspection inspection, ItemRow[] rows)
    {
        return inspection.DescribedObjects.Where(objectIds => rows.Any(row => row.ObjectId == objectIds[0])).Select(static objectIds => objectIds.Count);
    }

    private static async Task<ItemRow[]> CreateRowsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var objectReader = desktop.GetService<ObjectReader>();
        var rows = new ItemRow[DoubledChunkSizes.Sum()];

        for (var index = 0; index < rows.Length; index++)
        {
            var wall = await objectReader.OpenAsync($"{desktop.Walls[index].Id}", documentId: null, cancellationToken);
            rows[index] = new ItemRow(index, wall.ObjectId, content: null, static (_, _) => { });
        }

        return rows;
    }
}
