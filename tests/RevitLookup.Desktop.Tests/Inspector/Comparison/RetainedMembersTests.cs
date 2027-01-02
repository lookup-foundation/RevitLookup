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

using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class RetainedMembersTests
{
    /// <summary>
    ///     The number of the objects that the window reads without a command.
    /// </summary>
    private const int ObjectLimit = 5_000;

    private static readonly TimeSpan RequestDuration = TimeSpan.FromMilliseconds(200);

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Select_NextSetWithEqualValues_RemovesMembersOnceAfterReading(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, layout, desktop.Walls.Take(20), cancellationToken);
        var previousNames = FindNames(window.Comparison);
        var similarWalls = desktop.Walls.GroupBy(wall => wall.Name).First(type => type.Count() > 5).Take(5);

        // Act
        var frames = Record(window, () => desktop.Addin.Selection.Select([.. similarWalls]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousNames.Except(FindNames(window.Comparison))).IsNotEmpty();
            await Assert.That(frames.Where(static frame => frame.IsReading)).IsNotEmpty().And.All(frame => frame.Names.Split('\n').Where(previousNames.Contains).SequenceEqual(previousNames));
            await Assert.That(FindMembers(window.Comparison)).All(static member => member.Values is { ObjectCount: 5, IsDifferent: true });
        }
    }

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    public async Task Select_ObjectsOfOtherClass_RemovesOtherMembersWithFirstValues(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, layout, desktop.Walls.Take(4), cancellationToken);
        var previousNames = string.Join('\n', FindNames(window.Comparison));
        var doors = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(4);

        // Act
        var frames = Record(window, () => desktop.Addin.Selection.Select([.. doors]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousNames).Contains("WallType");
            await Assert.That(frames.Where(static frame => !frame.HasValues)).IsNotEmpty().And.All(frame => frame.HasSkeletons && frame.Names == previousNames);
            await Assert.That(frames.SkipWhile(static frame => frame.HasValues).Where(static frame => frame.HasValues)).IsNotEmpty().And.All(static frame => !frame.Names.Contains("WallType"));
        }
    }

    [Test]
    public async Task Cancel_PartOfNextSet_RemovesMembersWithEqualValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, ComparisonLayout.List, desktop.Walls.Take(20), cancellationToken);
        desktop.Addin.Selection.Select([.. desktop.Walls.Skip(20).Take(20)]);
        await window.WaitAsync(() => Advance() && window.Comparison is { IsReading: true, Comparison.ReadCount: > 1 }, cancellationToken);
        var hasEqualValues = FindMembers(window.Comparison).Any(static member => !member.Values.IsDifferent);

        // Act
        window.Inspector.CancelCommand.Execute(null);
        await window.WaitAsync(() => Advance() && !window.Comparison.IsReading, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hasEqualValues).IsTrue();
            await Assert.That(window.Comparison.CanReadAll).IsTrue();
            await Assert.That(FindMembers(window.Comparison)).IsNotEmpty().And.All(static member => member.Values.IsDifferent);
        }
    }

    [Test]
    public async Task Open_SetAboveLimit_RemovesMembersWithEqualValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, ComparisonLayout.Table, ["Door", "Window"], cancellationToken);
        var previousNames = FindNames(window.Comparison);

        // Act
        await desktop.RequestWindowAsync(cancellationToken, [.. Enumerable.Range(10_000, ObjectLimit + 1).Select(static number => $"Object {number}")]);
        await window.WaitForSetAsync(ObjectLimit, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousNames).Contains("Length");
            await Assert.That(window.Comparison.CanReadAll).IsTrue();
            await Assert.That(FindNames(window.Comparison)).DoesNotContain("Length");
        }
    }

    [Test]
    public async Task SetColumnVisibility_MemberDuringReading_RemovesColumn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, ComparisonLayout.Table, desktop.Walls.Take(4), cancellationToken);
        desktop.Addin.Selection.Select([.. desktop.Walls.Take(5)]);
        await window.WaitAsync(() => Advance() && window.Comparison.Comparison is { ObjectCount: 5, ReadCount: 0 }, cancellationToken);

        // Act
        window.Comparison.Table.SetColumnVisibility(FindMembers(window.Comparison).First(static member => member.Name == "Length"), isVisible: false);

        // Assert
        await Assert.That(FindNames(window.Comparison)).Contains("Area").And.DoesNotContain("Length");
    }

    [Test]
    public async Task Select_NextSetOfSortedTable_HasOrderOfPreviousSet(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenAsync(desktop, ComparisonLayout.Table, desktop.Walls.Take(4), cancellationToken);
        window.Click(window.ShowColumn("Length").FindVisible<TextBlock>().First());

        // Act
        desktop.Addin.Selection.Select([.. desktop.Walls.Take(8)]);
        await window.WaitForSetAsync(objectCount: 8, cancellationToken);

        // Assert
        var step = window.Comparison;
        var length = FindMembers(step).First(static member => member.Name == "Length");
        await Assert.That(step.Rows.OfType<ItemRow>().Select(row => step.ComparedObjects.FindValue(row, length)!.Number!.Value)).Count().IsEqualTo(8).And.IsInOrder();
    }

    [Test]
    public async Task Select_NextSetWithSearchInValues_ShowsSkeletonsBeforeFirstValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, ComparisonLayout.List, desktop.Walls.Take(4), cancellationToken);
        window.Comparison.SearchText = desktop.Walls[0].Name;
        ConnectedDesktop.RunJobs();

        // Act
        var frames = Record(window, () => desktop.Addin.Selection.Select([.. desktop.Walls.Take(5)]));

        // Assert
        await Assert.That(frames.Where(static frame => frame is { IsReading: true, HasValues: false })).IsNotEmpty().And.All(static frame => frame.HasSkeletons);
    }

    [Test]
    public async Task Select_NextSet_PreservesHeightOfHeader(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, ComparisonLayout.Table, desktop.Walls.Take(4), cancellationToken);

        // Act
        var frames = Record(window, () => desktop.Addin.Selection.Select([.. desktop.Walls.Take(5)]));

        // Assert
        await Assert.That(frames).Contains(static frame => !frame.HasValues);
        await Assert.That(frames.Select(static frame => frame.HeaderHeight).Distinct()).HasSingleItem();
    }

    private static IEnumerable<ComparedMemberRow> FindMembers(ComparisonStep step)
    {
        return step.Layout switch
        {
            ComparisonLayout.Table => step.Table.Columns,
            ComparisonLayout.Charts => step.Rows.OfType<ChartCard>().Select(static card => card.Member).OfType<ComparedMemberRow>(),
            _ => step.Rows.OfType<ComparedMemberRow>()
        };
    }

    private static string[] FindNames(ComparisonStep step)
    {
        return [.. FindMembers(step).Select(static member => member.Name)];
    }

    private static async Task<LookupWindow> OpenAsync(ConnectedDesktop desktop, ComparisonLayout layout, IEnumerable<object> items, CancellationToken cancellationToken)
    {
        object[] objects = [.. items];
        var window = await desktop.RequestWindowAsync(cancellationToken, objects);
        window.Resize(width: 1400, height: 900);
        window.Inspector.Comparison.Layout = layout;
        window.Inspector.Comparison.HasCommonValues = false;
        await window.WaitForSetAsync(objects.Length, cancellationToken);

        if (DirectRequests.Current is { } requests)
        {
            requests.Duration = RequestDuration;
        }

        return window;
    }

    private bool Advance()
    {
        _timeProvider.Advance(RequestDuration);
        ConnectedDesktop.RunJobs();

        return true;
    }

    private IReadOnlyList<Content> Record(LookupWindow window, Action act)
    {
        var recorder = new FrameRecorder<Content>(_timeProvider, () => Content.Create(window));
        recorder.Record(TimeSpan.FromSeconds(5), act);

        return [.. recorder.Frames.Select(static frame => frame.Content)];
    }

    /// <summary>
    ///     Represents the visible content of a set.
    /// </summary>
    /// <param name="IsReading"><see langword="true" /> if Revit reads the objects; otherwise, <see langword="false" />.</param>
    /// <param name="HasValues"><see langword="true" /> if a member has a value; otherwise, <see langword="false" />.</param>
    /// <param name="HasSkeletons"><see langword="true" /> if a skeleton replaces a value; otherwise, <see langword="false" />.</param>
    /// <param name="HeaderHeight">The height of the header of the table, or <see langword="null" /> in another layout.</param>
    /// <param name="Names">The names of the members, one in each line.</param>
    private sealed record Content(bool IsReading, bool HasValues, bool HasSkeletons, double? HeaderHeight, string Names)
    {
        public static Content Create(LookupWindow window)
        {
            var step = window.Comparison;
            var members = FindMembers(step).ToArray();

            return new Content(step.IsReading, members.Any(static member => !member.IsPending), window.FindVisible<Skeleton>().Any(), window.FindVisible<DataGridColumnHeader>().FirstOrDefault()?.Bounds.Height, string.Join('\n', FindNames(step)));
        }
    }
}
