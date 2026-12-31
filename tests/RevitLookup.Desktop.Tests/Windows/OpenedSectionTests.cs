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
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Workspace;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

/// <summary>
///     Opens the objects of a document and of the application in their sections.
/// </summary>
[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class OpenedSectionTests
{
    private const string SamplePath = "Samples[\"Sample 1\"]";

    [Test]
    public async Task Open_SampleAfterWall_ShowsItsRowInSectionApplicationAndPreservesSectionModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var modelStep = window.Inspector.CurrentStep;

        // Act
        await InspectSampleAsync(desktop, window, cancellationToken);
        var row = window.Explorer.Tree.SelectedRows.Single();
        var samplePath = window.OpenedObject?.Path;
        window.Open(Section.Model);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((row.Parent!.Name, row.Name)).IsEqualTo(("Samples", "Sample 1"));
            await Assert.That(samplePath).IsEqualTo(SamplePath);
            await Assert.That(window.Inspector.CurrentStep).IsEqualTo(modelStep);
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { desktop.Walls[0].Id });
        }
    }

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
    public async Task Open_Wall_SendsNoOtherRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var (describeCount, branchCount) = CountRequests();

        // Act
        await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[1]);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(CountRequests()).IsEqualTo((describeCount + 1, branchCount + 1));

        (int Describe, int Branches) CountRequests()
        {
            return (desktop.Requests!.Count("inspection/describe"), desktop.Requests.Count("tree/getBranches"));
        }
    }

    [Test]
    [Arguments(Section.Model, $"{SamplePath}.Palette", Section.Application)]
    [Arguments(Section.Model, "Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]", Section.Application)]
    [Arguments(Section.Application, SamplePath, Section.Application)]
    [Arguments(Section.Model, SamplePath, Section.Application)]
    [Arguments(Section.Application, "875211.WallType", Section.Model)]
    [Arguments(Section.Application, "Document.ProjectInformation", Section.Model)]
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
    public async Task Open_SampleAfterWall_ChangesSectionOnceAndNeverShowsSampleInSectionModel(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var wallName = window.Inspector.CurrentStep!.Target.Name;
        var sample = await desktop.GetService<ObjectReader>().OpenAsync(SamplePath, documentId: null, cancellationToken);
        desktop.Addin.Revit.Delay = TimeSpan.FromMilliseconds(responseMilliseconds);
        var recorder = new FrameRecorder<(Section Section, string? Name)>(timeProvider, () => (window.ViewModel.Section, window.Inspector.CurrentStep?.Target.Name));

        // Act
        recorder.Record(TimeSpan.FromSeconds(2), () => window.ViewModel.Open(new WindowRequest { ObjectIds = [sample.ObjectId] }));

        // Assert
        var frames = recorder.Frames.Select(static frame => frame.Content).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(frames.TakeWhile(static frame => frame.Section is Section.Model)).IsEquivalentTo([(Section.Model, (string?)wallName)]);
            await Assert.That(frames.SkipWhile(static frame => frame.Section is Section.Model)).All(static frame => frame.Section is Section.Application);
            await Assert.That(frames[^1].Name).IsEqualTo("Sample 1");
        }
    }

    private static async Task InspectSampleAsync(ConnectedDesktop desktop, MainWindow window, CancellationToken cancellationToken)
    {
        await desktop.OpenSampleAsync();
        await window.WaitAsync(() => window.ViewModel.Section is Section.Application, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
    }
}
