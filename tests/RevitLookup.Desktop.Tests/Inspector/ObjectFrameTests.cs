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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ObjectFrameTests
{
    private static readonly TimeSpan RecordingDuration = TimeSpan.FromSeconds(1);
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task Open_NextObjectOfKnownClass_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isInspectionDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var objectReader = desktop.GetService<ObjectReader>();
        var previousWall = await objectReader.OpenAsync($"{desktop.Walls[2].Id}", documentId: null, cancellationToken);
        var nextWall = await objectReader.OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);
        window.Inspector.Open([previousWall.ObjectId]);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        var recorder = CreateRecorder(window, profiler);

        // Act
        recorder.Record(RecordingDuration, () => window.Inspector.Open([nextWall.ObjectId]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames).Count().IsEqualTo(2);
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
            await Assert.That(recorder.Frames[^1].Content.Step).IsEqualTo($"Wall {desktop.Walls[1].Id}");
            await Assert.That(recorder.Frames[^1].Content.UnreadRowCount).IsEqualTo(0);
            await Assert.That(recorder.Frames[^1].Content.Status).StartsWith($"{profiler.Members.Count} evaluated, ");
            await Assert.That(profiler.Members).Count().IsEqualTo(window.Members.Count(member => member.Member.ComputationMilliseconds is not null));
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task Follow_NextObjectOfKnownClass_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isInspectionDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);
        await SelectAsync(desktop.Walls[2]);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        var recorder = CreateRecorder(window, profiler);

        // Act
        await SelectAsync(desktop.Walls[1]);
        recorder.Record(RecordingDuration, () => { });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames.Select(frame => frame.Content.Step)).IsEquivalentTo([$"Wall {desktop.Walls[2].Id}", $"Wall {desktop.Walls[1].Id}"], CollectionOrdering.Matching);
            await Assert.That(recorder.Frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
            await Assert.That(recorder.Frames[^1].Content.UnreadRowCount).IsEqualTo(0);
            await Assert.That(recorder.Frames[^1].Content.Status).StartsWith($"{profiler.Members.Count} evaluated, ");
        }

        // The notification passes the connection without the clock of the test
        async Task SelectAsync(SampleElement element)
        {
            var previousStep = window.Inspector.CurrentStep;
            desktop.Addin.Selection.Select([element]);
            await window.WaitAsync(() => window.IsReplacing || window.Inspector.CurrentStep != previousStep, cancellationToken);
        }
    }

    [Test]
    public async Task Open_UnknownClass_UpdatesProfilerOnceInDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isInspectionDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var level = desktop.Addin.Revit.Session.Document!.GetElements("Levels")[0];
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(50);
        var recorder = new FrameRecorder<(string Step, string Status, int MemberCount)>(_timeProvider, () => (window.Inspector.CurrentStep!.Target.Name, window.Inspector.CurrentStep!.Status, profiler.Members.Count));

        // Act
        recorder.Record(TimeSpan.FromSeconds(3), () => desktop.Addin.Selection.Select([level]));

        // Assert
        var times = recorder.Frames.Skip(1).Select(frame => frame.Time).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(times.Length).IsGreaterThan(2);
            await Assert.That(times.Zip(times.Skip(1), (time, nextTime) => nextTime - time)).All(interval => interval >= InspectorViewModel.ReplacementDelay);
            await Assert.That(recorder.Frames.Select(frame => frame.Content.MemberCount)).DoesNotContain(0);
            await Assert.That(window.Members).All(member => !member.IsUnread);
        }
    }

    [Test]
    public async Task Refresh_OtherTimes_PreservesSelectionAndPositionOfProfiler(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isInspectionDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var rows = profiler.Members.ToArray();
        window.BottomTable.ScrollIntoView(rows[40], column: null);
        ConnectedDesktop.Settle();
        var firstRow = FindFirstVisibleRow(window);
        profiler.SelectedMember = profiler.Members.Single(member => member.Name is "Width");
        desktop.Addin.Revit.MemberDurations = new Dictionary<string, TimeSpan> { ["Width"] = TimeSpan.FromMilliseconds(40) };

        // Act
        CreateRecorder(window, profiler).Record(RecordingDuration, () => window.Inspector.Refresh());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(profiler.Members[0].Name).IsEqualTo("Width");
            await Assert.That(profiler.SelectedMember).IsEqualTo(profiler.Members[0]);
            await Assert.That(profiler.Members.SequenceEqual(rows)).IsTrue();
            await Assert.That(FindFirstVisibleRow(window)).IsEqualTo(firstRow);
        }
    }

    private static object? FindFirstVisibleRow(MainWindow window)
    {
        return window.BottomTable.FindVisible<DataGridRow>().OrderBy(row => row.Bounds.Y).First().DataContext;
    }

    private FrameRecorder<ObjectFrame> CreateRecorder(MainWindow window, ProfilerViewModel profiler)
    {
        return new FrameRecorder<ObjectFrame>(_timeProvider, () => ObjectFrame.Create(window, profiler));
    }

    private async Task<MainWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 1000);
        await window.WaitForMembersAsync(cancellationToken);
        _timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);

        return window;
    }
}
