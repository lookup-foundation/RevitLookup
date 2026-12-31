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

using Avalonia.Input;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DetailsFrameTests
{
    private static readonly TimeSpan RecordingDuration = TimeSpan.FromSeconds(1);
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    public async Task Open_NextObject_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var nextWall = GetCurtainWall(desktop);
        var nextObject = await desktop.GetService<ObjectReader>().OpenAsync($"{nextWall.Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);

        // Act
        var frames = Record(window, () => window.Inspector.Open([nextObject.ObjectId]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(frames).Count().IsEqualTo(2);
            await Assert.That(frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
            await Assert.That(frames[^1].Content.Step).IsEqualTo($"Wall {nextWall.Id}");
            await Assert.That(frames[^1].Content.Title).IsEqualTo(nextWall.Name);
            await Assert.That(frames[^1].Content.Picture).IsEqualTo(typeof(GeometryPreviewViewModel));
        }
    }

    [Test]
    public async Task Open_FirstObjectWithSlowDescription_ShowsItAtOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 1000);
        var firstObject = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Delay = InspectorViewModel.ReplacementDelay * 1.5;

        // Act
        var frames = Record(window, () => window.Inspector.Open([firstObject.ObjectId]));

        // Assert
        var firstFrame = frames.First(frame => frame.Content.Title.Length > 0);

        using (Assert.Multiple())
        {
            await Assert.That(firstFrame.Content.Title).IsEqualTo(desktop.Walls[0].Name);
            await Assert.That(firstFrame.Time).IsEqualTo(desktop.Addin.Revit.Delay);
        }
    }

    [Test]
    public async Task Open_ObjectDuringReadingOfSet_ShowsItAfterLastResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 1000);
        var objectReader = desktop.GetService<ObjectReader>();
        var firstObject = await objectReader.OpenAsync($"{desktop.Walls[1].Id}", documentId: null, cancellationToken);
        var nextObject = await objectReader.OpenAsync($"{GetCurtainWall(desktop).Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(5);
        window.Inspector.Open([firstObject.ObjectId, nextObject.ObjectId]);

        // Act
        var frames = Record(window, () => window.Inspector.Open([nextObject.ObjectId]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(frames[^1].Content.Title).IsEqualTo(GetCurtainWall(desktop).Name);
            await Assert.That(frames[^1].Content.Picture).IsEqualTo(typeof(GeometryPreviewViewModel));
            await Assert.That(frames[^1].Time).IsLessThan(InspectorViewModel.ReplacementDelay);
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task Select_NextMember_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await SelectAsync(window, "Location", cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);

        // Act
        var frames = Record(window, () => window.Inspector.CurrentStep!.SelectedRow = window.GetMember("WallType"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(frames.Select(frame => frame.Content.Title)).IsEquivalentTo(["Location", "WallType"], CollectionOrdering.Matching);
            await Assert.That(frames[^1].Time).IsLessThanOrEqualTo(InspectorViewModel.ReplacementDelay);
            await Assert.That(frames[^1].Content.Picture).IsEqualTo(typeof(LayersPicture));
            await Assert.That(window.DetailsValues["Class"]).IsEqualTo("Autodesk.Revit.DB.WallType");
        }
    }

    [Test]
    public async Task Select_MemberWithSlowObject_ShowsListDataAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        await SelectAsync(window, "Location", cancellationToken);
        desktop.Addin.Revit.Delay = 2 * RecordingDuration;

        // Act
        var frames = Record(window, () => window.Inspector.CurrentStep!.SelectedRow = window.GetMember("WallType"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(frames.Select(frame => frame.Content.Title)).IsEquivalentTo(["Location", "WallType"], CollectionOrdering.Matching);
            await Assert.That(frames[^1].Time).IsEqualTo(InspectorViewModel.ReplacementDelay);
            await Assert.That(window.Inspector.Details.Content!.Values.Single(namedValue => namedValue.Name is "Class").Text).IsNull();
        }
    }

    [Test]
    public async Task Select_MembersWithPressedKey_ShowsCurrentMemberAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenAsync(desktop, new ObjectWithElements(desktop.Walls), cancellationToken);
        await SelectAsync(window, "Element1", cancellationToken);
        var keyInterval = InspectorViewModel.ReplacementDelay / 10;

        // Act
        for (var time = TimeSpan.Zero; time < InspectorViewModel.ReplacementDelay; time += keyInterval)
        {
            window.Press(window.Inspector.CurrentStep!.SelectedRow == window.GetMember("Element1") ? PhysicalKey.ArrowDown : PhysicalKey.ArrowUp);
            _timeProvider.Advance(keyInterval);
        }

        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Inspector.Details.Source).IsEqualTo(window.Inspector.CurrentStep!.SelectedRow);
    }

    [Test]
    [Arguments("Walls", PreviewKind.Shape)]
    [Arguments("Casework", PreviewKind.Shape)]
    [Arguments("Rooms", PreviewKind.RoomBoundary)]
    [Arguments("Sheets", PreviewKind.Sheet)]
    [Arguments("Materials", PreviewKind.Color)]
    public async Task Open_ObjectWithSlowPicture_PreservesPositionsOfFacts(string category, PreviewKind previewKind, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var elements = desktop.Addin.Revit.Session.ActiveDocument!.GetElements(category).Where(element => element.PreviewKind == previewKind).ToArray();
        var objectReader = desktop.GetService<ObjectReader>();
        var previousObject = await objectReader.OpenAsync($"{elements[1].Id}", documentId: null, cancellationToken);
        var nextObject = await objectReader.OpenAsync($"{elements[0].Id}", documentId: null, cancellationToken);
        await OpenAsync(desktop, window, nextObject, cancellationToken);
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(100);
        await OpenAsync(desktop, window, previousObject, cancellationToken);
        await window.WaitAsync(() =>
        {
            _timeProvider.Advance(DirectRequests.Current.Duration);

            return window.Inspector.Details.Picture is not PendingPicture;
        }, cancellationToken);
        ConnectedDesktop.Settle();

        // Act
        var frames = Record(window, () => window.Inspector.Open([nextObject.ObjectId])).Select(frame => frame.Content).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(frames.Select(frame => frame.Title)).IsEquivalentTo([previousObject.Name, nextObject.Name, nextObject.Name], CollectionOrdering.Matching);
            await Assert.That(frames[1].Picture).IsEqualTo(typeof(PendingPicture));
            await Assert.That(frames[1].Positions).IsNotEmpty();
            await Assert.That(frames[2].Positions).IsEqualTo(frames[1].Positions);
            await Assert.That(frames[1].PictureBounds).IsNotNull();
            await Assert.That(frames[2].PictureBounds).IsEqualTo(frames[1].PictureBounds);
        }
    }

    [Test]
    public async Task Open_ObjectWithSlowPicture_RequestsPictureOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: _timeProvider, isDirect: true);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var inspection = (DirectInspection)desktop.GetService<IInspection>();
        var objectReader = desktop.GetService<ObjectReader>();
        var previousObject = await objectReader.OpenAsync($"{desktop.Walls[2].Id}", documentId: null, cancellationToken);
        var nextObject = await objectReader.OpenAsync($"{GetCurtainWall(desktop).Id}", documentId: null, cancellationToken);
        desktop.Addin.Revit.Delay = InspectorViewModel.ReplacementDelay * 0.4;
        await OpenAsync(desktop, window, previousObject, cancellationToken);
        var previousCount = inspection.PreviewRequestCount;

        // Act
        var frames = Record(window, () => window.Inspector.Open([nextObject.ObjectId]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(frames[^1].Content.Picture).IsEqualTo(typeof(GeometryPreviewViewModel));
            await Assert.That(inspection.PreviewRequestCount - previousCount).IsEqualTo(1);
        }
    }

    private IReadOnlyList<FrameRecorder<DetailsFrame>.Frame> Record(MainWindow window, Action act)
    {
        var recorder = new FrameRecorder<DetailsFrame>(_timeProvider, () => DetailsFrame.Create(window));
        recorder.Record(RecordingDuration, act);

        return recorder.Frames;
    }

    private static SampleElement GetCurtainWall(ConnectedDesktop desktop)
    {
        return desktop.Walls.First(static wall => wall.PreviewKind is PreviewKind.Shape);
    }

    private async Task OpenAsync(ConnectedDesktop desktop, MainWindow window, InspectedObject inspectedObject, CancellationToken cancellationToken)
    {
        window.Inspector.Open([inspectedObject.ObjectId]);
        await desktop.WaitForNextObjectAsync(window, _timeProvider, cancellationToken);
    }

    private async Task SelectAsync(MainWindow window, string memberName, CancellationToken cancellationToken)
    {
        window.Inspector.CurrentStep!.SelectedRow = window.GetMember(memberName);
        _timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.Settle();
    }

    private Task<MainWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        return OpenAsync(desktop, desktop.Walls[0], cancellationToken);
    }

    private async Task<MainWindow> OpenAsync(ConnectedDesktop desktop, object item, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, item);
        window.Resize(width: 1400, height: 1000);
        await window.WaitForMembersAsync(cancellationToken);
        _timeProvider.Advance(DetailsViewModel.RequestDelay);
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.Settle();

        return window;
    }
}
