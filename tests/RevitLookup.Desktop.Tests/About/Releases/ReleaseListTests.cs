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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Markdown;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.About.Updates;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.About.Releases;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ReleaseListTests
{
    private const int ReleaseCount = 31;

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(200)]
    public async Task Opening_NotesOfEachLength_FillViewportAndNextOne(int paragraphCount, CancellationToken cancellationToken)
    {
        // Act
        using var list = await OpenList.CreateAsync(CreateReleases(ReleaseCount, paragraphCount), cancellationToken);

        // Assert
        var contentHeight = list.View.Extent.Height - list.View.Viewport.Height;
        using (Assert.Multiple())
        {
            await Assert.That(contentHeight).IsGreaterThanOrEqualTo(list.View.Viewport.Height);
            await Assert.That(contentHeight - list.Entries[^1].Bounds.Height).IsLessThan(list.View.Viewport.Height).Because("the text of each release takes time");
            await Assert.That(list.Entries.Count).IsLessThan(ReleaseCount);
        }
    }

    [Test]
    public async Task Opening_ReleasesShorterThanViewport_ShowsEachOne(CancellationToken cancellationToken)
    {
        // Act
        using var list = await OpenList.CreateAsync(CreateReleases(count: 2, paragraphCount: 1), cancellationToken);

        // Assert
        await Assert.That(list.Entries).Count().IsEqualTo(2);
        await Assert.That(list.About.HasNextRelease).IsFalse();
    }

    [Test]
    public async Task Scroll_ToEnd_ShowsNextReleaseUntilLastOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var list = await OpenList.CreateAsync(CreateReleases(ReleaseCount, paragraphCount: 10), cancellationToken);
        var firstNotes = list.FindNotes();
        List<int> counts = [list.Entries.Count];

        // Act
        while (list.About.HasNextRelease)
        {
            list.View.ScrollToEnd();
            ConnectedDesktop.Settle();
            counts.Add(list.Entries.Count);
        }

        list.View.ScrollToHome();
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(counts).IsInOrder().And.HasDistinctItems();
            await Assert.That(counts[^1]).IsEqualTo(ReleaseCount);
            await Assert.That(list.FindNotes().Take(firstNotes.Count).SequenceEqual(firstNotes)).IsTrue().Because("a scroll back creates no text again");
        }
    }

    [Test]
    public async Task NewRelease_AtTop_IsInView(CancellationToken cancellationToken)
    {
        // Arrange
        var releases = CreateReleases(ReleaseCount, paragraphCount: 10);
        using var list = await OpenList.CreateAsync(releases, cancellationToken);
        var entries = list.Entries;

        // Act
        list.Report([CreateRelease("New", paragraphCount: 10), .. releases]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(list.View.Offset.Y).IsEqualTo(0);
            await Assert.That(((Release)list.Entries[0].DataContext!).Name).IsEqualTo("New");
            await Assert.That(list.Entries.Skip(1).Take(entries.Count).SequenceEqual(entries)).IsTrue().Because("the view creates only the text of the new release");
        }
    }

    [Test]
    public async Task NewRelease_AboveViewport_PreservesPlaceOfText(CancellationToken cancellationToken)
    {
        // Arrange
        var releases = CreateReleases(ReleaseCount, paragraphCount: 10);
        using var list = await OpenList.CreateAsync(releases, cancellationToken);
        list.View.ScrollToEnd();
        ConnectedDesktop.Settle();
        var entries = list.Entries;
        var offset = list.View.Offset.Y;
        var places = entries.Select(list.GetPlace).ToArray();

        // Act
        list.Report([CreateRelease("New", paragraphCount: 10), .. releases]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(list.View.Offset.Y).IsGreaterThan(offset);
            await Assert.That(list.Entries.Skip(1).Take(entries.Count).SequenceEqual(entries)).IsTrue();
            await Assert.That(entries.Skip(1).Select(list.GetPlace).SequenceEqual(places.Skip(1))).IsTrue().Because("only the former first release receives a line above its name");
        }
    }

    [Test]
    public async Task Click_NotesHigherThanViewport_PreservesOffset(CancellationToken cancellationToken)
    {
        // Arrange
        using var list = await OpenList.CreateAsync(CreateReleases(ReleaseCount, paragraphCount: 200), cancellationToken);
        list.View.Offset = new Vector(0, 1000);
        ConnectedDesktop.Settle();
        var place = list.GetPlace(list.Entries[0]);
        var point = new Point(place.Left + 20, list.GetPlace(list.View).Center.Y);

        // Act
        list.Window.MouseDown(point, MouseButton.Left);
        list.Window.MouseUp(point, MouseButton.Left);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That((list.Window.FocusManager!.GetFocusedElement() as Visual)?.FindAncestorOfType<MarkdownView>()).IsNotNull();
        await Assert.That(list.View.Offset.Y).IsEqualTo(1000);
    }

    private static UpdateRelease[] CreateReleases(int count, int paragraphCount)
    {
        return [.. Enumerable.Range(0, count).Select(index => CreateRelease($"1.{count - index}.0", paragraphCount))];
    }

    private static UpdateRelease CreateRelease(string name, int paragraphCount)
    {
        return new UpdateRelease { Name = name, Version = name, Notes = string.Join("\n\n", Enumerable.Range(1, paragraphCount).Select(number => $"Paragraph {number} of {name}")), PublishedAt = DateTimeOffset.UnixEpoch, PageUrl = $"https://example.com/{name}" };
    }

    /// <summary>
    ///     Represents a window with the section and the releases of a test.
    /// </summary>
    private sealed class OpenList : IDisposable
    {
        private readonly FakeTimeProvider _timeProvider = new();
        private readonly UpdateViewModel _update;
        private readonly FakeUpdates _updates;

        private OpenList(FakeUpdates updates, UpdateMonitor monitor)
        {
            var session = new RevitSession();
            session.Initialize(new InitializeResult { ProtocolVersion = "1.0", ProductVersion = "1.1.0", RevitVersion = "2027", Language = "en-US", Capabilities = [], Documents = [], BackgroundColor = "#FFFFFF" }, processId: null);

            _updates = updates;
            _update = new UpdateViewModel(monitor, session, _timeProvider);
            About = new AboutViewModel(session, _update, new ProductFolders { RoamingPath = "Roaming", LocalPath = "Local", WpfPath = "Wpf" });
            Window = new Window { FontFamily = new FontFamily("fonts:Inter#Inter"), Content = new AboutView(About, new ContentDialogService()), Width = 1000, Height = 900 };
        }

        public AboutViewModel About { get; }

        public IReadOnlyList<Control> Entries => [.. Window.GetVisualDescendants().OfType<ItemsControl>().Single(static control => control.Name is "ReleaseList").GetRealizedContainers()];

        public ScrollViewer View => Window.GetVisualDescendants().OfType<ScrollViewer>().Single(static control => control.Name is "NotesView");

        public Window Window { get; }

        public static async Task<OpenList> CreateAsync(IReadOnlyList<UpdateRelease> releases, CancellationToken cancellationToken)
        {
            var updates = new FakeUpdates();
            updates.Report(new UpdateState { Stage = UpdateStage.Latest, Releases = releases });
            var monitor = new UpdateMonitor(updates, NullLogger<UpdateMonitor>.Instance);
            await monitor.RunAsync(cancellationToken);

            var list = new OpenList(updates, monitor);
            list.Window.Show();
            ConnectedDesktop.Settle();

            return list;
        }

        public IReadOnlyList<MarkdownView> FindNotes()
        {
            return [.. Window.GetVisualDescendants().OfType<MarkdownView>()];
        }

        public Rect GetPlace(Visual visual)
        {
            return new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(Window)!.Value);
        }

        public void Report(IReadOnlyList<UpdateRelease> releases)
        {
            _updates.Report(new UpdateState { Stage = UpdateStage.Latest, Releases = releases });
            ConnectedDesktop.Settle();
            _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
            ConnectedDesktop.Settle();
        }

        public void Dispose()
        {
            Window.Close();
            About.Dispose();
            _update.Dispose();
        }
    }
}
