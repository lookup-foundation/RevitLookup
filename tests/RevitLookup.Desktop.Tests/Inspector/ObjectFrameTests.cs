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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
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
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var objectReader = desktop.GetService<ObjectReader>();
        var previousWall = await objectReader.OpenAsync($"{desktop.Walls[2].Id}", documentId: null, cancellationToken);
        var nextWall = await objectReader.OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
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
            await Assert.That(recorder.Frames[^1].Content.Path).IsEqualTo($"Wall {desktop.Walls[1].Id}");
            await Assert.That(recorder.Frames[^1].Content.UnreadRowCount).IsEqualTo(0);
            await Assert.That(recorder.Frames[^1].Content.Status).StartsWith($"{profiler.Members.Count} evaluated, ");
            await Assert.That(profiler.Members).Count().IsEqualTo(window.Members.Count(member => member.Member.ComputationMilliseconds is not null));
        }
    }

    [Test]
    [Arguments(10)]
    [Arguments(20)]
    [Arguments(100)]
    public async Task Open_NextObjectAfterFasterResponses_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var nextWall = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
        var recorder = CreateRecorder(window, profiler);

        // Act
        recorder.Record(RecordingDuration, () => window.Inspector.Open([nextWall.ObjectId]));

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {desktop.Walls[0].Id}", $"Wall {desktop.Walls[1].Id}", profiler);
    }

    [Test]
    public async Task Open_DescriptionAfterValues_ShowsPreviousAndCompleteNextOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var nextWall = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);
        ((DirectInspection)desktop.GetService<IInspection>()).IsDescriptionLast = true;
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(100) };
        var recorder = CreateRecorder(window, profiler);

        // Act
        recorder.Record(RecordingDuration, () => window.Inspector.Open([nextWall.ObjectId]));

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {desktop.Walls[0].Id}", $"Wall {desktop.Walls[1].Id}", profiler);
    }

    [Test]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task Follow_NextObjectOfKnownClass_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        await FollowAsync(desktop, window, desktop.Walls[1], cancellationToken);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
        await FollowAsync(desktop, window, desktop.Walls[2], cancellationToken);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        var recorder = CreateRecorder(window, profiler);

        // Act
        await FollowAsync(desktop, window, desktop.Walls[1], cancellationToken);
        recorder.Record(RecordingDuration, () => { });

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {desktop.Walls[2].Id}", $"Wall {desktop.Walls[1].Id}", profiler);
        await Assert.That(recorder.Frames).Count().IsEqualTo(2).Because("the tree marks the object together with the list");
    }

    [Test]
    [Arguments(10)]
    [Arguments(20)]
    public async Task Follow_NextObjectAfterFasterResponses_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
        var recorder = CreateRecorder(window, profiler);

        // Act
        await FollowAsync(desktop, window, desktop.Walls[1], cancellationToken);
        recorder.Record(RecordingDuration, () => { });

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {desktop.Walls[0].Id}", $"Wall {desktop.Walls[1].Id}", profiler);
    }

    [Test]
    public async Task Follow_RowOfUnreadPageAndSlowResponse_MarksRowOnceAfterList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(100);
        await FollowAsync(desktop, window, desktop.Walls[2], cancellationToken);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        var recorder = CreateRecorder(window, profiler);

        // Act
        await FollowAsync(desktop, window, desktop.Walls[1], cancellationToken);
        recorder.Record(RecordingDuration, () => { });

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {desktop.Walls[2].Id}", $"Wall {desktop.Walls[1].Id}", profiler);
        await Assert.That(recorder.Frames.Select(frame => frame.Content.MarkedRow)).IsEquivalentTo([$"{desktop.Walls[2].Id}", string.Empty, $"{desktop.Walls[1].Id}"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task Select_NextRowOfKnownClass_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        window.Resize(width: 1400, height: 1400);
        await window.WaitForObjectAsync(cancellationToken);
        var rows = window.Explorer.Tree.SelectedRows[0].Parent!.Children;
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
        window.Click(rows[1]);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        var recorder = CreateRecorder(window, profiler);

        // Act
        recorder.Record(RecordingDuration, () => window.Click(rows[2]));

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {rows[1].Name}", $"Wall {rows[2].Name}", profiler);
        await Assert.That(recorder.Frames.Skip(1).Select(frame => frame.Content.MarkedRow)).All(row => row == rows[2].Name).Because("the tree marks the row at the click");
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    public async Task OpenPath_ValueOfKnownClass_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        await window.WaitForObjectAsync(cancellationToken);
        await EnterPathAsync($"{desktop.Walls[2].Id}.WallType");
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
        window.Explorer.OpenPathCommand.Execute(window.Explorer.Path);
        await AdvanceUntilAsync(() => window.Inspector.HasPath);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
        await EnterPathAsync($"{desktop.Walls[1].Id}.WallType");
        var recorder = CreateRecorder(window, profiler);

        // Act
        recorder.Record(RecordingDuration, () => window.Explorer.OpenPathCommand.Execute(window.Explorer.Path));

        // Assert
        await AssertReplacedOnceAsync(recorder, $"Wall {desktop.Walls[2].Id} › WallType", $"Wall {desktop.Walls[1].Id} › WallType", profiler);
        await Assert.That(recorder.Frames).Count().IsEqualTo(2).Because("the tree marks the object together with the list");

        async Task EnterPathAsync(string text)
        {
            window.Explorer.IsSearchOpen = true;
            window.Explorer.SearchText = text;
            await AdvanceUntilAsync(() => window.Explorer.Path is not null && window.Explorer.LoadCommand.ExecutionTask is { IsCompleted: true });
        }

        Task AdvanceUntilAsync(Func<bool> condition)
        {
            return window.WaitAsync(() =>
            {
                _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

                return condition();
            }, cancellationToken);
        }
    }

    [Test]
    public async Task Open_UnknownClass_UpdatesProfilerOnceInDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var level = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0];
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(100);
        var recorder = new FrameRecorder<(string Step, string Status, int MemberCount)>(_timeProvider, () => (window.Inspector.CurrentStep!.Target.Name, window.Inspector.CurrentStep!.Status, profiler.Members.Count));

        // Act
        await FollowAsync(desktop, window, level, cancellationToken);
        recorder.Record(TimeSpan.FromSeconds(3), () => { });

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
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var rows = profiler.Members.ToArray();
        window.BottomTable.ScrollIntoView(rows[^1], column: null);
        ConnectedDesktop.Settle();
        var firstRow = FindFirstVisibleRow(window);
        profiler.SelectedMember = profiler.Members.Single(member => member.Name is "Width");
        desktop.Addin.Revit.Settings = new EmulatorSettings { MemberDelay = new SlowMembers(TimeSpan.FromMilliseconds(40), "Width") };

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

    /// <summary>
    ///     Asserts that the path, the list, the details, the status bar, and the profiler change in one frame.
    /// </summary>
    private static async Task AssertReplacedOnceAsync(FrameRecorder<ObjectFrame> recorder, string previousPath, string nextPath, ProfilerViewModel profiler)
    {
        var contents = recorder.Frames.Select(frame => frame.Content with { MarkedRow = string.Empty }).ToArray();
        contents = contents.Where((content, index) => index == 0 || content != contents[index - 1]).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(contents.Select(content => content.Path)).IsEquivalentTo([previousPath, nextPath], CollectionOrdering.Matching);
            await Assert.That(contents[^1].UnreadRowCount).IsEqualTo(0);
            await Assert.That(contents[^1].Status).StartsWith($"{profiler.Members.Count} evaluated, ");
            await Assert.That(recorder.Frames.First(frame => frame.Content.Path == nextPath).Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
        }
    }

    private static async Task FollowAsync(ConnectedDesktop desktop, MainWindow window, SampleElement element, CancellationToken cancellationToken)
    {
        var previousStep = window.Inspector.CurrentStep;
        desktop.Select(element);
        await window.WaitAsync(() => window.IsReplacing || window.Inspector.CurrentStep != previousStep, cancellationToken);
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
