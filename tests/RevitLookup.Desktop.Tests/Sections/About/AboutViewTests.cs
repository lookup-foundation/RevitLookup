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
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Markdown;
using LookupFoundation.UI.Avalonia.Navigation;
using Microsoft.Extensions.Logging.Abstractions;
using ProMarkdown.Controls;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.About;
using RevitLookup.Desktop.Sections.About.Software;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.Testing.Timing;
using RevitLookup.Updates.Releases;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections.About;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class AboutViewTests : IAsyncDisposable
{
    private GitHubServer _server = null!;
    private EmulatedUpdates _updates = null!;

    [Before(Test)]
    public async Task StartServerAsync(CancellationToken cancellationToken)
    {
        _server = await GitHubServer.StartAsync(cancellationToken);
        _updates = new EmulatedUpdates(revitVersion: 2027, ReleaseCatalog.FirstVersion, new GitHubReleases(new HttpClient { BaseAddress = _server.Address }), TimeProvider.System, NullLoggerFactory.Instance);
    }

    [Test]
    public async Task UpdateButton_EachStep_InstallsUpdateAfterRevitCloses(CancellationToken cancellationToken)
    {
        // Arrange
        await PublishUpdateAsync(cancellationToken);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);
        var actions = new List<string>();

        // Act
        foreach (var stage in new[] { UpdateStage.Ready, UpdateStage.Waiting })
        {
            actions.Add($"{Find<Button>(window, "UpdateButton").Content}");
            Click(window, "UpdateButton");
            await WaitForStageAsync(window, stage, cancellationToken);
        }

        var versionBeforeRestart = $"{_updates.InstalledProduct.Version}";
        await _updates.RestartAsync(revitVersion: 2027);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(actions).IsEquivalentTo(["Download", "Install"], CollectionOrdering.Matching);
            await Assert.That(versionBeforeRestart).IsEqualTo("1.0.0");
            await Assert.That($"{_updates.InstalledProduct.Version}").IsEqualTo("1.1.0");
        }
    }

    [Test]
    public async Task UpdateButton_Check_ShowsProgressWithoutSkeleton(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };

        // Act
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Find<ProgressBar>(window, "CheckProgress")).Member(static progress => progress.IsEffectivelyVisible, static isVisible => isVisible.IsTrue()).And.Member(static progress => progress.IsIndeterminate, static isIndeterminate => isIndeterminate.IsTrue());
            await Assert.That(window.FindVisible<Skeleton>()).IsEmpty();
            await Assert.That(Find<Button>(window, "UpdateButton").IsEffectivelyEnabled).IsFalse();
        }
    }

    [Test]
    public async Task UpdateButton_DamagedFile_OffersDownloadAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await PublishUpdateAsync(cancellationToken);
        _server.Settings = _server.Settings with { Error = ResponseError.DamagedFile };
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);
        var failure = (Find<TextBlock>(window, "UpdateTitle").Text, Find<TextBlock>(window, "UpdateDescription").Text);

        // Act
        _server.Settings = _server.Settings with { Error = ResponseError.None };
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That(failure.Item1).IsEqualTo("Failed to download version 1.1.0");
        await Assert.That(failure.Item2).StartsWith("The file is damaged. Download it again.");
        await Assert.That(Find<TextBlock>(window, "UpdateTitle").Text).IsEqualTo("Version 1.1.0 is ready to install");
    }

    [Test]
    public async Task UpdateButton_WithoutNetwork_ShowsFailureUntilConnectionReturns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Error = ResponseError.Connection };
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);
        var failure = (Find<TextBlock>(window, "UpdateTitle").Text, Find<Button>(window, "UpdateButton").Content);

        // Act
        _server.Settings = _server.Settings with { Error = ResponseError.None };
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(failure).IsEqualTo(("Failed to check for updates", "Try Again"));
        await Assert.That(Find<TextBlock>(window, "UpdateTitle").Text).IsEqualTo("This is the latest version");
    }

    [Test]
    public async Task Releases_NewVersion_ShowsNotesOfEachRelease(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var releasesBefore = FindReleases(window);

        // Act
        _server.Settings = new GitHubSettings { HasNewVersion = true };
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(releasesBefore[0]).IsEqualTo("1.0.0 Installed");
            await Assert.That(FindReleases(window).Take(2)).IsEquivalentTo(["1.1.0 Available", "1.0.0 Installed"], CollectionOrdering.Matching);
            await Assert.That(FindStatuses(window)).IsEquivalentTo(["Available", "Installed"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Releases_NoNotes_ShowsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Act
        await ShowNotesAsync(window, string.Empty, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<TextBlock>().Count(static text => text.Text is "No release notes")).IsEqualTo(1);
        await Assert.That(window.FindVisible<MarkdownView>()).IsEmpty();
    }

    [Test]
    public async Task Releases_WheelOverWideTable_ScrollsPage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width: 800, height: 700);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var row = $"|{string.Concat(Enumerable.Repeat("Parameter value|", 12))}";
        await ShowNotesAsync(window, $"{row}\n|{string.Concat(Enumerable.Repeat("---|", 12))}\n{row}\n\n{string.Join("\n\n", Enumerable.Repeat("Paragraph", 100))}", cancellationToken);
        var view = Find<ScrollViewer>(window, "NotesView");
        var table = FindNotes(window).SelectMany(static notes => notes.GetVisualDescendants()).OfType<ScrollViewer>().Single(static table => table.Extent.Width > table.Viewport.Width);

        // Act
        window.MouseWheel(table.TranslatePoint(new Point(20, 20), window)!.Value, new Vector(0, -1));
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(view.Offset.Y).IsGreaterThan(0);
        await Assert.That(table.Offset).IsEqualTo(Vector.Zero);
    }

    [Test]
    public async Task Releases_FirstRequest_ShowSkeleton(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };

        await _updates.RestartAsync(revitVersion: 2026);
        using var desktop = await StartAsync(cancellationToken);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Find<Control>(window, "ReleaseSkeleton").IsEffectivelyVisible).IsTrue();
            await Assert.That(Find<Control>(window, "UpdateBox").GetVisualDescendants().OfType<Skeleton>()).IsEmpty();
            await Assert.That(FindReleases(window)).IsEmpty();
        }
    }

    [Test]
    public async Task Releases_RequestAfterRestart_ShowStoredNotes(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };
        await _updates.RestartAsync(revitVersion: 2027);
        using var desktop = await StartAsync(cancellationToken);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await window.WaitAsync(() => FindReleases(window).Count > 0, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(FindReleases(window)[0]).IsEqualTo("1.0.0 Installed");
            await Assert.That(Find<Control>(window, "ReleaseSkeleton").IsEffectivelyVisible).IsFalse();
            await Assert.That(Find<ProgressBar>(window, "CheckProgress").IsEffectivelyVisible).IsTrue();
        }
    }

    [Test]
    public async Task Releases_WithoutConnection_OfferSearchAndPage(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Error = ResponseError.Connection };
        await _updates.RestartAsync(revitVersion: 2026);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);
        var emptyState = Find<EmptyState>(window, "NoReleases");
        var description = emptyState.Description;
        var isVisible = emptyState.IsEffectivelyVisible;
        var page = emptyState.GetVisualDescendants().OfType<HyperlinkButton>().Single().NavigateUri;
        var button = emptyState.GetVisualDescendants().OfType<Button>().First(static button => button is not HyperlinkButton);
        var buttonText = button.Content;

        // Act
        _server.Settings = _server.Settings with { Error = ResponseError.None };
        window.Click(button);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisible).IsTrue();
            await Assert.That(description).IsEqualTo("The connection to GitHub failed. Check your network and try again.");
            await Assert.That(buttonText).IsEqualTo("Try Again");
            await Assert.That(page).IsEqualTo(new Uri("https://github.com/lookup-foundation/RevitLookup/releases"));
            await Assert.That(emptyState.IsEffectivelyVisible).IsFalse();
            await Assert.That(FindReleases(window)).IsNotEmpty();
        }
    }

    [Test]
    public async Task Releases_FailedCheck_ShowStoredNotesWithTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var releasesBefore = FindReleases(window);
        var lastCheck = Find<TextBlock>(window, "UpdateDescription").Text;
        _server.Settings = new GitHubSettings { Error = ResponseError.Connection };

        // Act
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(lastCheck).StartsWith("Last check: ");
            await Assert.That(Find<TextBlock>(window, "UpdateDescription").Text).IsEqualTo($"The connection to GitHub failed. Check your network and try again.{Environment.NewLine}{lastCheck}");
            await Assert.That(FindReleases(window)).IsEquivalentTo(releasesBefore, CollectionOrdering.Matching);
            await Assert.That(Find<EmptyState>(window, "NoReleases").IsEffectivelyVisible).IsFalse();
        }
    }

    [Test]
    public async Task Releases_SameListAfterCheck_PreserveControlsAndScroll(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        await window.WaitAsync(() => FindNotes(window) is { Count: > 0 } notes && notes.All(static text => !text.IsRendering), cancellationToken);
        var view = Find<ScrollViewer>(window, "NotesView");
        view.Offset = new Vector(0, 300);
        ConnectedDesktop.RunJobs();
        var notes = FindNotes(window);
        var about = (AboutViewModel)window.ViewModel.GetSection(Section.About);
        var checkedAt = about.Update.State.CheckedAt;

        // Act
        Click(window, "UpdateButton");
        await window.WaitAsync(() => about.Update.State.CheckedAt > checkedAt, cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(FindNotes(window)).IsEquivalentTo(notes, CollectionOrdering.Matching);
        await Assert.That(view.Offset).IsEqualTo(new Vector(0, 300));
    }

    [Test]
    public async Task Releases_ClearedCache_ShowSkeletonUntilResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { Delay = TimeSpan.FromHours(1) };

        // Act
        await _updates.ClearCacheAsync();
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);
        var isSkeletonVisible = Find<Control>(window, "ReleaseSkeleton").IsEffectivelyVisible;
        var releasesDuringCheck = FindReleases(window);
        _server.Settings = new GitHubSettings();
        await _updates.ClearCacheAsync();
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isSkeletonVisible).IsTrue();
            await Assert.That(releasesDuringCheck).IsEmpty();
            await Assert.That(FindReleases(window)[0]).IsEqualTo("1.0.0 Installed");
            await Assert.That(Find<Control>(window, "ReleaseSkeleton").IsEffectivelyVisible).IsFalse();
        }
    }

    [Test]
    public async Task Releases_InstalledUpdate_HasStatus(CancellationToken cancellationToken)
    {
        // Arrange
        await PublishUpdateAsync(cancellationToken);
        await _updates.Contract.DownloadAsync(cancellationToken);
        await WaitForServiceAsync(UpdateStage.Ready, cancellationToken);
        await _updates.Contract.InstallAsync(cancellationToken);

        // Act
        await _updates.RestartAsync(revitVersion: 2027);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width: 1200, height: 12000);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(FindReleases(window)).IsEquivalentTo(["1.1.0 Installed", "1.0.0 ", "0.9.0 ", "0.8.0 ", "0.7.0 ", "0.6.0 "], CollectionOrdering.Matching);
    }

    [Test]
    public async Task SectionMenu_NewVersion_HasDotStatusAndTipInEachWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        await desktop.OpenTwoWindowsAsync(cancellationToken);
        var dotCountBefore = desktop.Windows.Sum(static window => window.FindVisible<InfoBadge>().Count());

        // Act
        await PublishUpdateAsync(cancellationToken);
        await Polling.WaitUntilAsync(() => desktop.Windows.All(static window => window.FindVisible<InfoBadge>().Any()), cancellationToken);

        // Assert
        var items = desktop.Windows.Select(static window => window.FindVisible<InfoBadge>().Single().FindAncestorOfType<ListBoxItem>()!).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(dotCountBefore).IsEqualTo(0);
            await Assert.That(items).All(static item => item.DataContext is NavigationItem { Parameter: Section.About });
            await Assert.That(items).All(static item => AutomationProperties.GetItemStatus(item) is "Update available");
            await Assert.That(items).All(static item => ToolTip.GetTip(item) is "About: version 1.1.0 is available");
        }
    }

    [Test]
    public async Task Copy_ContextMenuOfValue_PutsReportOnClipboard(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var value = window.FindVisible<SelectableTextBlock>().Single(static text => text.Text is "2027, build 27.4.0.32");

        // Act
        await window.OpenMenuAsync(value, cancellationToken);
        window.FindVisible<MenuItem>().Single().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ConnectedDesktop.RunJobs();

        // Assert
        var lines = (await window.Clipboard!.TryGetTextAsync())!.Split(Environment.NewLine);
        using (Assert.Multiple())
        {
            await Assert.That(lines.Select(line => line.Split(": ")[0])).IsEquivalentTo(["Version", "Revit", "Runtime", "Last check"], CollectionOrdering.Matching);
            await Assert.That(lines[0]).IsEqualTo("Version: 1.0.0");
            await Assert.That(lines[1]).IsEqualTo("Revit: 2027, build 27.4.0.32");
        }
    }

    [Test]
    public async Task SoftwareButton_Click_OpensDialogUntilItCloses(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);

        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Act
        Click(window, "SoftwareButton");
        var dialogs = window.FindVisible<ContentDialog>().ToArray();
        var software = window.FindVisible<SoftwareListView>().Single().FindVisible<HyperlinkButton>().Select(static link => link.Content).ToArray();
        window.FindVisible<Button>().Single(static button => button.Name is "PART_CloseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(dialogs).HasSingleItem();
        await Assert.That(software).Contains("Avalonia");
        await Assert.That(window.FindVisible<ContentDialog>()).IsEmpty();
    }

    public async ValueTask DisposeAsync()
    {
        await _updates.DisposeAsync();
        await _server.DisposeAsync();
    }

    private Task<ConnectedDesktop> StartAsync(CancellationToken cancellationToken)
    {
        return ConnectedDesktop.StartAsync(cancellationToken, addin: new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLoggerFactory.Instance, _updates));
    }

    private async Task PublishUpdateAsync(CancellationToken cancellationToken)
    {
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { HasNewVersion = true };
        await _updates.Contract.CheckAsync(cancellationToken);
        await WaitForServiceAsync(UpdateStage.Available, cancellationToken);
    }

    private Task WaitForServiceAsync(UpdateStage stage, CancellationToken cancellationToken)
    {
        return Polling.WaitUntilAsync(async () => (await _updates.Contract.GetStateAsync(cancellationToken)).Stage == stage, cancellationToken);
    }

    private static async Task<LookupWindow> OpenSectionAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.About);

        return window;
    }

    private static async Task WaitForStageAsync(LookupWindow window, UpdateStage stage, CancellationToken cancellationToken)
    {
        var about = (AboutViewModel)window.ViewModel.GetSection(Section.About);
        await window.WaitAsync(() => about.Update.State.Stage == stage, cancellationToken);
        ConnectedDesktop.RunJobs();
    }

    private static IReadOnlyList<string> FindReleases(LookupWindow window)
    {
        return [.. Find<ItemsControl>(window, "ReleaseList").Items.OfType<Release>().Select(static release => $"{release.Name} {release.Status}")];
    }

    private static async Task ShowNotesAsync(LookupWindow window, string notes, CancellationToken cancellationToken)
    {
        Find<ItemsControl>(window, "ReleaseList").ItemsSource = new[] { new Release(new UpdateRelease { Name = "1.0.0", Notes = notes, PublishedAt = DateTimeOffset.UnixEpoch, PageUrl = "https://example.com/1.0.0" }) };
        ConnectedDesktop.RunJobs();
        await window.WaitAsync(() => FindNotes(window).All(static notes => !notes.IsRendering), cancellationToken);
        ConnectedDesktop.RunJobs();
    }

    private static IReadOnlyList<MarkdownTextBlock> FindNotes(LookupWindow window)
    {
        return [.. window.GetVisualDescendants().OfType<MarkdownTextBlock>()];
    }

    private static IReadOnlyList<string> FindStatuses(LookupWindow window)
    {
        return [.. Find<ItemsControl>(window, "ReleaseList").GetVisualDescendants().OfType<Badge>().Where(badge => badge.IsEffectivelyVisible).Select(badge => $"{badge.Content}")];
    }

    private static TControl Find<TControl>(LookupWindow window, string name) where TControl : Control
    {
        return window.GetVisualDescendants().OfType<TControl>().Single(control => control.Name == name);
    }

    private static void Click(LookupWindow window, string name)
    {
        window.Click(Find<Button>(window, name));
    }
}
