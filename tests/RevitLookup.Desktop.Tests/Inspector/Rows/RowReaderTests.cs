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

using Avalonia.Threading;
using RevitLookup.Desktop.Inspector.Rows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Rows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RowReaderTests
{
    [Test]
    public async Task SetVisibleRows_HiddenRequestsWaitForEachOther_SkipsHiddenRows()
    {
        // Arrange
        var rows = new[] { new SampleRow("CrossSection"), new SampleRow("CurtainGrid"), new SampleRow("Flipped"), new SampleRow("Width") };
        var reader = new SampleReader(slowRow: rows[0]) { IsSequential = true };
        reader.SetQueue(rows);
        reader.SetVisibleRows(rows[..3]);

        // Act
        reader.SetVisibleRows(rows[3..]);
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(reader.RequestedNames).IsEquivalentTo(["CrossSection", "Width"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReduceRequests_RequestsWaitForEachOther_SendsOnlyFirstRequest()
    {
        // Arrange
        var rows = new[] { new SampleRow("CrossSection"), new SampleRow("CurtainGrid"), new SampleRow("Flipped") };
        var reader = new SampleReader(slowRow: rows[0]) { IsSequential = true };
        reader.SetQueue(rows);
        reader.SetVisibleRows(rows);

        // Act
        reader.PartLength = 2;
        reader.ReduceRequests();
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(reader.RequestedNames).IsEquivalentTo(["CrossSection"], CollectionOrdering.Matching);
    }

    private sealed class SampleRow : InspectorRow
    {
        public SampleRow(string name)
        {
            Name = name;
            IsUnread = true;
        }

        public override string Name { get; }

        public void Fill()
        {
            IsUnread = false;
        }
    }

    private sealed class SampleReader(SampleRow slowRow) : RowReader<SampleRow>
    {
        public List<string> RequestedNames { get; } = [];

        public int PartLength { get; set; } = 1;

        protected override async Task ReadAsync(IReadOnlyList<SampleRow> rows, CancellationToken cancellationToken)
        {
            RequestedNames.AddRange(rows.Select(static row => row.Name));
            if (rows.Contains(slowRow))
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            foreach (var row in rows)
            {
                row.Fill();
            }
        }

        protected override IEnumerable<SampleRow[]> SplitVisibleRows(SampleRow[] rows, IEnumerable<SampleRow> queue)
        {
            return rows.Chunk(PartLength);
        }

        protected override SampleRow[] SelectNextRows(IEnumerable<SampleRow> rows)
        {
            return [];
        }
    }
}
