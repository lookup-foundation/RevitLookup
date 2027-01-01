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

using Autodesk.Revit.DB;
using Avalonia.Threading;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Parameters;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ComparisonStepTests
{
    /// <summary>
    ///     The number of the objects that the window reads without a command.
    /// </summary>
    private const int ObjectLimit = 5_000;

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task Open_WallsOfTwoTypes_ShowsNumberOfWallsOfEachType(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var types = desktop.Walls.GroupBy(wall => wall.Name).Where(type => type.Count() > 3).Take(2).ToArray();

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. types[0].Take(3), .. types[1].Take(2)]);
        await window.WaitForSetAsync(objectCount: 5, cancellationToken);

        // Assert
        var texts = window.GetRowTexts("WallType");
        await Assert.That(texts).Contains(text => text.StartsWith(types[0].Key, StringComparison.Ordinal) && text.EndsWith("(3)", StringComparison.Ordinal));
        await Assert.That(texts).Contains(text => text.StartsWith(types[1].Key, StringComparison.Ordinal) && text.EndsWith("(2)", StringComparison.Ordinal));
    }

    [Test]
    public async Task Open_LargeSet_ReportsCountOfReadObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(100), cancellationToken);

        // Act
        var statuses = await OpenPanelsAsync(window, readCount: 200, cancellationToken);

        // Assert
        var counts = statuses.Select(status => int.Parse(status.Split(' ')[0])).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(statuses).All(status => status.EndsWith(" of 1,567 objects read", StringComparison.Ordinal));
            await Assert.That(counts).Count().IsGreaterThan(2);
            await Assert.That(counts).IsInOrder();
            await Assert.That(window.Comparison.IsReading).IsTrue();
        }
    }

    [Test]
    public async Task Cancel_LargeSet_ShowsReadObjectsAndStopsRequests(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(100), cancellationToken);
        await OpenPanelsAsync(window, readCount: 100, cancellationToken);

        // Act
        window.Inspector.CancelCommand.Execute(null);
        Advance();
        var readCount = window.Comparison.Comparison.ReadCount;
        Advance();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Comparison.Comparison.ReadCount).IsEqualTo(readCount).And.IsLessThan(1567);
            await Assert.That(window.Comparison.IsReading).IsFalse();
            await Assert.That(window.Comparison.CanReadAll).IsTrue();
            await Assert.That(window.Comparison.Status).IsEqualTo($"{readCount} of 1,567 objects read");
            await Assert.That(window.Comparison.Rows.OfType<ComparedMemberRow>().First(row => row.Name == "Symbol").Values.ObjectCount).IsEqualTo(readCount);
        }
    }

    [Test]
    public async Task ReadAll_CanceledSet_ReadsOtherObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(100), cancellationToken);
        await OpenPanelsAsync(window, readCount: 100, cancellationToken);
        window.Inspector.CancelCommand.Execute(null);
        var readCount = window.Comparison.Comparison.ReadCount;
        await desktop.ChangeDelayAsync(TimeSpan.Zero, cancellationToken);

        // Act
        window.Inspector.ReadAllCommand.Execute(null);
        while (window.Comparison.IsReading)
        {
            Advance();
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(readCount).IsLessThan(1567);
            await Assert.That(window.Comparison.Comparison.ReadCount).IsEqualTo(1567);
            await Assert.That(window.Comparison.Status).IsEmpty();
            await Assert.That(window.Comparison.CanReadAll).IsFalse();
        }
    }

    [Test]
    public async Task Open_ParametersOfCanceledSet_ContainsUnreadObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(100), cancellationToken);
        await OpenPanelsAsync(window, readCount: 100, cancellationToken);
        window.Inspector.CancelCommand.Execute(null);
        var previousStep = window.Comparison;
        var readCount = previousStep.Comparison.ReadCount;

        // Act
        GetMember(window, "Parameters").OpenCommand.Execute(null);
        await window.WaitAsync(() =>
        {
            Advance();

            return window.Inspector.CurrentStep is ComparisonStep step && step != previousStep;
        }, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Comparison.ObjectCount).IsGreaterThan(readCount);
    }

    [Test]
    public async Task ReadAll_SetAboveLimit_ReadsOtherObjects(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAboveLimitAsync(desktop, cancellationToken);
        var status = window.Comparison.Status;

        // Act
        window.Inspector.ReadAllCommand.Execute(null);
        await window.WaitForSetAsync(ObjectLimit + 1, cancellationToken);

        // Assert
        await Assert.That(status).IsEqualTo("5,000 of 5,001 objects read");
        await Assert.That(window.Comparison.CanReadAll).IsFalse();
    }

    [Test]
    public async Task Refresh_CanceledReadingOfAllObjects_ReadsObjectsUpToLimit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAboveLimitAsync(desktop, cancellationToken);
        var previousComparison = window.Comparison.Comparison;
        window.Inspector.ReadAllCommand.Execute(null);
        window.Inspector.CancelCommand.Execute(null);

        // Act
        window.Inspector.RefreshCommand.Execute(null);
        await window.WaitAsync(() => window.Comparison is { IsReading: false } step && step.Comparison != previousComparison, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Status).IsEqualTo("5,000 of 5,001 objects read");
        await Assert.That(window.Comparison.CanReadAll).IsTrue();
    }

    [Test]
    public async Task Open_NextObjectDuringReading_CancelsReading(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(100), cancellationToken);
        await OpenPanelsAsync(window, readCount: 100, cancellationToken);
        var step = window.Comparison;

        // Act
        desktop.Addin.Selection.Select([desktop.Walls[0]]);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        var readCount = step.Comparison.ReadCount;
        Advance();

        // Assert
        await Assert.That(window.OpenedObject?.Element?.ElementId).IsEqualTo(desktop.Walls[0].Id);
        await Assert.That(step.Comparison.ReadCount).IsEqualTo(readCount).And.IsLessThan(1567);
    }

    [Test]
    public async Task ChangeOptions_OtherPriorityDuringFirstReading_EndsReading(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        DirectRequests.Current!.Duration = TimeSpan.FromSeconds(1);
        desktop.Addin.Selection.Select([.. desktop.Walls.Take(2)]);
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));

            return window.Inspector.CurrentStep is ComparisonStep { IsReading: true };
        }, cancellationToken);

        DirectRequests.Current.Duration = TimeSpan.Zero;

        // Act
        Dispatcher.UIThread.Invoke(() => window.Inspector.MemberList.HasPrivateMembers = true, DispatcherPriority.Background);
        await window.WaitAsync(() => window.Comparison.Comparison.ReadCount == 2, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.IsReading).IsFalse();
    }

    [Test]
    public async Task ChangeLayout_ReadSet_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(20)]);
        await window.WaitForSetAsync(objectCount: 20, cancellationToken);
        var requestCount = desktop.Requests!.Count("inspection/readMembers");

        // Act
        var rowTypes = new List<Type>();
        foreach (var layout in new[] { ComparisonLayout.Table, ComparisonLayout.Charts, ComparisonLayout.List })
        {
            window.Inspector.Comparison.Layout = layout;
            ConnectedDesktop.RunJobs();
            rowTypes.Add(window.Comparison.Rows[^1].GetType());
        }

        // Assert
        await Assert.That(rowTypes.Distinct()).Count().IsEqualTo(3);
        await Assert.That(desktop.Requests.Count("inspection/readMembers")).IsEqualTo(requestCount);
    }

    [Test]
    public async Task ChangeLayout_AfterReturnToSet_ShowsChartsInDetails(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(12)]);
        window.Resize(width: 1400, height: 900);
        await window.WaitForSetAsync(objectCount: 12, cancellationToken);
        var expectedNames = window.Comparison.Overview.Charts.Select(static card => card.Name).ToArray();

        // Act
        window.Inspector.Comparison.Layout = ComparisonLayout.Charts;
        ConnectedDesktop.RunJobs();
        var chartsInLayout = window.Comparison.Overview.Charts;
        await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: MembersStep { HasContent: true } }, cancellationToken);
        await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(12)]);
        await window.WaitForSetAsync(objectCount: 12, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.List;
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(chartsInLayout).IsEmpty();
            await Assert.That(window.Comparison.Overview.Charts.Select(static card => card.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching).And.IsNotEmpty();
            await Assert.That(window.FindVisible<DetailsView>().Single().FindVisible<ChartCardView>()).Count().IsEqualTo(expectedNames.Length);
        }
    }

    [Test]
    public async Task Refresh_ChangedValue_ReplacesPreviousValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        var hasEmptyList = false;
        window.Comparison.PropertyChanged += (_, _) => hasEmptyList |= window.Comparison.Rows.Count == 0;

        // Act
        desktop.Change(desktop.Walls[1], nameof(Element.Pinned), !desktop.Walls[1].Object.Pinned);
        window.Inspector.RefreshCommand.Execute(null);
        await window.WaitAsync(() => window.Comparison.Rows.OfType<ComparedMemberRow>().Any(row => row is { Name: nameof(Element.Pinned), Values.Frequencies.Count: 2 }), cancellationToken);

        // Assert
        await Assert.That(hasEmptyList).IsFalse();
    }

    [Test]
    public async Task Cancel_RefreshWithoutResponse_ShowsPreviousValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(3)]);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        var rows = window.Comparison.Rows;
        await desktop.ChangeDelayAsync(TimeSpan.FromSeconds(10), cancellationToken);

        // Act
        window.Inspector.RefreshCommand.Execute(null);
        window.Inspector.CancelCommand.Execute(null);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Comparison.Rows).IsEquivalentTo(rows, CollectionOrdering.Matching);
        await Assert.That(window.Comparison.Status).IsEqualTo("0 of 3 objects read");
        await Assert.That(window.Comparison.CanReadAll).IsTrue();
    }

    [Test]
    public async Task Filter_ReadSet_OpensObjectsWithoutRequestOfValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.GroupBy(wall => wall.Parameters.Count).MaxBy(group => group.Count())!.Take(20);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. walls]);
        await window.WaitForSetAsync(objectCount: 20, cancellationToken);
        var requestCount = desktop.Requests!.Count("inspection/readMembers");
        var orientation = GetMember(window, "Orientation");
        var segment = orientation.Segments[0];

        // Act
        segment.FilterCommand.Execute(segment.Values);
        await window.WaitForSetAsync(segment.Values.ObjectCount, cancellationToken);
        var names = window.Inspector.Path.Select(step => step.Target.Name).ToArray();
        var isDifferent = GetMember(window, "Orientation").Values.IsDifferent;
        window.Inspector.GoBackCommand.Execute(null);
        await window.WaitForSetAsync(objectCount: 20, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).IsEquivalentTo(["20 objects", $"Orientation: {segment.Text}"], CollectionOrdering.Matching);
            await Assert.That(isDifferent).IsFalse();
            await Assert.That(desktop.Requests.Count("inspection/readMembers")).IsEqualTo(requestCount);
        }
    }

    [Test]
    public async Task Filter_RefreshWithoutResponse_ReadsChangedValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var walls = desktop.Walls.GroupBy(static wall => wall.Parameters.Count).MaxBy(static group => group.Count())!.Take(20).ToArray();
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        var segment = GetMember(window, "Orientation").Segments[0];
        foreach (var wall in walls)
        {
            desktop.Change(wall, SampleParameter.MarkKey, "D");
        }

        DirectRequests.Current!.Duration = TimeSpan.FromSeconds(10);
        window.Inspector.RefreshCommand.Execute(null);
        ConnectedDesktop.RunJobs();
        DirectRequests.Current.Duration = TimeSpan.Zero;

        // Act
        segment.FilterCommand.Execute(segment.Values);
        await window.WaitForSetAsync(segment.Values.ObjectCount, cancellationToken);

        // Assert
        await Assert.That(GetMember(window, "Mark").Values.Frequencies.Select(static frequency => frequency.Text!)).IsEquivalentTo(["D"]);
    }

    [Test]
    public async Task UpdateNumbers_RoundingInSettings_JoinsEqualNumbers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(100)]);
        await window.WaitForSetAsync(objectCount: 100, cancellationToken);
        var area = GetMember(window, "Area");
        var valueCount = area.Distribution.GetFrequentValues(int.MaxValue).Values.Count;

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { DecimalDigitCount = 0 });
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(area.Distribution.GetFrequentValues(int.MaxValue).Values.Count).IsLessThan(valueCount);
        await Assert.That(area.Segments.Select(segment => segment.Values.Text)).All(text => !text.Contains('.'));
    }

    [Test]
    public async Task CreateCopyText_RowsOfTable_ContainsVisibleColumns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(3)]);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);
        var step = window.Comparison;
        step.Select(step.Objects.Take(2).ToArray(), step.Objects[0]);

        // Act
        var values = await window.Inspector.CreateCopyTextAsync(CopyFormat.Value) ?? string.Empty;
        var elementIds = await window.Inspector.CreateCopyTextAsync(CopyFormat.Id) ?? string.Empty;
        step.Table.CurrentMember = step.Table.Columns.Single(member => member.Name == "Length");
        step.Select([step.Objects[1]], step.Objects[1]);
        var currentValue = await window.Inspector.CreateCopyTextAsync(CopyFormat.Value);

        // Assert
        var lines = values.Split(Environment.NewLine).Select(line => line.Split('\t')).ToArray();
        var column = 1 + step.Table.Columns.Index().First(item => item.Item.Name == "Length").Index;
        using (Assert.Multiple())
        {
            await Assert.That(lines.Select(line => line.Length)).IsEquivalentTo([step.Table.Columns.Count + 1, step.Table.Columns.Count + 1]);
            await Assert.That(lines[1][column]).IsEqualTo(step.ComparedObjects.FindValue(step.Objects[1], step.Table.Columns[column - 1])!.CompleteText!);
            await Assert.That(currentValue).IsEqualTo(lines[1][column]);
            await Assert.That(elementIds.Split(Environment.NewLine)).IsEquivalentTo(desktop.Walls.Take(2).Select(wall => $"{wall.Id}"), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Open_ObjectsOfDifferentClasses_ContainsOnlyCommonMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var door = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors")[0];

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], door);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Assert
        var names = window.Comparison.Rows.OfType<ComparedMemberRow>().Select(row => row.Name).ToArray();
        await Assert.That(names).Contains("UniqueId").And.Contains("Comments").And.DoesNotContain("WallType").And.DoesNotContain("HandFlipped");
    }

    private static ComparedMemberRow GetMember(LookupWindow window, string name)
    {
        return window.Comparison.Rows.OfType<ComparedMemberRow>().First(row => row.Name == name);
    }

    private static async Task<LookupWindow> OpenSetAboveLimitAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. Enumerable.Range(1, ObjectLimit + 1).Select(static number => $"Object {number}")]);
        await window.WaitForSetAsync(ObjectLimit, cancellationToken);

        return window;
    }

    private async Task<IReadOnlyList<string>> OpenPanelsAsync(LookupWindow window, int readCount, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() =>
        {
            Advance();

            return window.FindRows().Any(row => row.Name == "Curtain Panels");
        }, cancellationToken);

        window.Click(window.FindRow("Curtain Panels"));
        var statuses = new List<string>();
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            if (window.Inspector.CurrentStep is ComparisonStep { Status.Length: > 0 } step && statuses.LastOrDefault() != step.Status)
            {
                statuses.Add(step.Status);
            }

            return window.Inspector.CurrentStep is ComparisonStep { Comparison.ReadCount: var count } && count >= readCount;
        }, cancellationToken);

        return statuses;
    }

    private void Advance()
    {
        for (var tick = 0; tick < 20; tick++)
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            ConnectedDesktop.RunJobs();
        }
    }
}
