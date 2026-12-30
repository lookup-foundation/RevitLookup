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

using RevitLookup.Contracts.Errors;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Items;
using StreamJsonRpc;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector;

internal sealed class ItemRowReaderTests
{
    private const int RowCount = 8;

    [Test]
    public async Task Read_SeveralDeletedObjects_RequestsOtherObjectsOnce(CancellationToken cancellationToken)
    {
        // Arrange
        var rows = CreateRows();
        var reader = new RecordingReader(static objectIds => objectIds.Where(static objectId => objectId is "o:2" or "o:5").ToArray() is { Length: > 0 } deletedIds ? new ObjectDeletedError { ObjectIds = deletedIds } : null);

        // Act
        await reader.RequestAsync(rows, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(reader.RowCounts).IsEquivalentTo([RowCount, RowCount - 2], CollectionOrdering.Matching);
            await Assert.That(rows.Where(static row => row.Failure == InspectorFailure.ObjectDeleted).Select(static row => row.ObjectId)).IsEquivalentTo(["o:2", "o:5"]);
        }
    }

    [Test]
    public async Task Read_OnlyDeletedObjects_SendsNoSecondRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var rows = CreateRows();
        var reader = new RecordingReader(static objectIds => new ObjectDeletedError { ObjectIds = objectIds });

        // Act
        await reader.RequestAsync(rows, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(reader.RowCounts).IsEquivalentTo([RowCount]);
            await Assert.That(rows.Select(static row => row.Failure)).All(static failure => failure == InspectorFailure.ObjectDeleted);
        }
    }

    [Test]
    public async Task Read_UnknownObject_FindsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        var rows = CreateRows();
        var reader = new RecordingReader(static objectIds => objectIds.Contains("o:3") ? new NotFoundError { MissingPart = "o:3" } : null);

        // Act
        await reader.RequestAsync(rows, cancellationToken);

        // Assert
        await Assert.That(rows.Where(static row => row.Failure is not null).Select(static row => row.ObjectId)).IsEquivalentTo(["o:3"]);
    }

    private static ItemRow[] CreateRows()
    {
        return Enumerable.Range(1, RowCount).Select(static number => new ItemRow(number, $"o:{number}", content: null, static (_, _) => { })).ToArray();
    }

    /// <summary>
    ///     Represents a reader that records its requests and rejects the ones with an unreadable object.
    /// </summary>
    private sealed class RecordingReader(Func<IReadOnlyList<string>, ContractError?> findError) : ItemRowReader
    {
        public List<int> RowCounts { get; } = [];

        public Task RequestAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
        {
            return ReadAsync(rows, cancellationToken);
        }

        protected override Task ReadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
        {
            return ReadReadableAsync(rows, cancellationToken);
        }

        protected override Task ReadContentAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
        {
            RowCounts.Add(rows.Count);

            return findError.Invoke([..rows.Select(static row => row.ObjectId)]) is { } error
                ? Task.FromException(new RemoteInvocationException("The request failed.", errorCode: 0, errorData: null, deserializedErrorData: error))
                : Task.CompletedTask;
        }

        protected override ItemRow[] SelectNextRows(IEnumerable<ItemRow> rows)
        {
            return rows.ToArray();
        }
    }
}
