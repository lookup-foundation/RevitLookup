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

using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Workspace;
using RevitLookup.Playground.Revit.Model.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class OpenedSectionTests
{
    private const string SamplePath = "Samples[\"Sample 1\"]";

    [Test]
    public async Task Open_SampleWithoutDocument_ShowsItsRowInSectionApplication(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!));
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        await InspectSampleAsync(desktop, window, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows.Single().Name).IsEqualTo("Sample 1");
    }

    [Test]
    public async Task Open_WallAfterSample_ShowsSectionModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await InspectSampleAsync(desktop, window, cancellationToken);

        // Act
        await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitAsync(() => window.ViewModel.Section is Section.Model, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
    }

    [Test]
    public async Task Open_Wall_FindsItsRowOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var searchCount = desktop.Requests!.Count("tree/getBranches");

        // Act
        await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[1]);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(desktop.Requests.Count("tree/getBranches")).IsEqualTo(searchCount + 1);
    }

    [Test]
    [Arguments(Section.Model, $"{SamplePath}.Palette", Section.Application)]
    [Arguments(Section.Model, "Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]", Section.Application)]
    [Arguments(Section.Application, SamplePath, Section.Application)]
    [Arguments(Section.Model, SamplePath, Section.Application)]
    [Arguments(Section.Application, "875211.WallType", Section.Model)]
    [Arguments(Section.Application, "Document.ActiveView", Section.Model)]
    public async Task OpenPath_ObjectOfAnySection_ShowsSectionWithItsStart(Section section, string path, Section expectedSection, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(section);
        await window.WaitForRowsAsync(cancellationToken);

        // Act
        await window.SearchAsync(path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.ViewModel.Section).IsEqualTo(expectedSection);
            await Assert.That(window.Inspector.RequestedPath).IsNotEmpty();
            await Assert.That(((WorkspaceViewModel)window.ViewModel.GetSection(section)).Explorer.IsSearchOpen).IsFalse();
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(10)]
    [Arguments(100)]
    [Arguments(400)]
    public async Task Open_SampleAfterWall_ChangesSectionOnceAndPreservesSectionModel(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var wallStep = window.Inspector.CurrentStep!;
        var sample = await desktop.GetService<ObjectReader>().OpenAsync(SamplePath, documentId: null, cancellationToken);
        desktop.Addin.Revit.Settings = new EmulatorSettings { Delay = TimeSpan.FromMilliseconds(responseMilliseconds) };
        var recorder = new FrameRecorder<(Section Section, string? Name)>(timeProvider, () => (window.ViewModel.Section, window.Inspector.CurrentStep?.Target.Name));

        // Act
        recorder.Record(TimeSpan.FromSeconds(4), () => window.ViewModel.Open(new WindowRequest { ObjectIds = [sample.ObjectId] }));

        var selectedRow = window.Explorer.Tree.SelectedRows.Single();
        var openedPath = window.OpenedObject?.Path;
        window.Open(Section.Model);

        // Assert
        var frames = recorder.Frames.Select(static frame => frame.Content).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(frames.TakeWhile(static frame => frame.Section is Section.Model)).IsEquivalentTo([(Section.Model, (string?)wallStep.Target.Name)]);
            await Assert.That(frames.SkipWhile(static frame => frame.Section is Section.Model)).All(static frame => frame.Section is Section.Application);
            await Assert.That(frames[^1].Name).IsEqualTo("Sample 1");
            await Assert.That((selectedRow.Parent!.Name, selectedRow.Name)).IsEqualTo(("Samples", "Sample 1"));
            await Assert.That(openedPath).IsEqualTo(SamplePath);
            await Assert.That(window.Inspector.CurrentStep).IsEqualTo(wallStep);
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
        }
    }

    [Test]
    public async Task Open_SampleInNewWindow_ShowsNothingInSectionModel(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var sample = await desktop.GetService<ObjectReader>().OpenAsync(SamplePath, documentId: null, cancellationToken);
        var recorder = new FrameRecorder<(Section Section, bool HasContent)>(timeProvider, () => (window.ViewModel.Section, window.Inspector.CurrentStep is not null || window.FindVisible<InspectorView>().Single().FindVisible<EmptyState>().Any()));

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => window.ViewModel.Open(new WindowRequest { ObjectIds = [sample.ObjectId] }));

        // Assert
        var frames = recorder.Frames.Select(static frame => frame.Content).ToArray();
        await Assert.That(frames.Skip(1)).DoesNotContain((Section.Model, true));
        await Assert.That(frames[^1]).IsEqualTo((Section.Application, true));
    }

    private static async Task InspectSampleAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        await desktop.OpenSampleAsync();
        await window.WaitAsync(() => window.ViewModel.Section is Section.Application, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
    }
}
