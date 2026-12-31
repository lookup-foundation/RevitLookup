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
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Markdown;
using Microsoft.Extensions.Logging.Abstractions;
using ProMarkdown.Controls;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.About;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class AboutViewTests : IDisposable
{
    /// <summary>
    ///     The notes with every Markdown element that they can contain.
    /// </summary>
    private const string EachElement = """
                                      # First level

                                      Text with **bold**, *italic*, ~~removed~~ words, and `code`.<br>Second line

                                      ![Large picture](LargePicture)

                                      ## Second level

                                      - Item
                                          - Nested item
                                      - [Link](https://example.com)

                                      ### Third level

                                      1. First
                                      2. Second

                                      #### Fourth level

                                      - [x] First
                                      - [x] Second
                                      - [ ] Third

                                      ##### Fifth level

                                      | Left | Right |
                                      |:-----|------:|
                                      | Text | 10    |

                                      ###### Sixth level

                                      > Quote

                                      > [!WARNING]
                                      > Text

                                      ```csharp
                                      var names = walls.Select(wall => wall.Name);
                                      ```

                                      ![Small picture](SmallPicture)

                                      ---
                                      """;

    private readonly GitHubServer _server = GitHubServer.Start();
    private readonly EmulatedUpdates _updates;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutViewTests" /> class.
    /// </summary>
    public AboutViewTests()
    {
        _updates = new EmulatedUpdates(revitVersion: 2027, GitHubReleases.Create(_server.Address), TimeProvider.System, NullLogger.Instance);
    }

    [Test]
    public async Task Show_Icon_IsSharpWithLargestScale(CancellationToken cancellationToken)
    {
        // Arrange
        const double largestScale = 2;
        using var desktop = await StartAsync(cancellationToken);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);

        // Assert
        var icon = window.FindVisible<Image>().First();
        await Assert.That(((Bitmap)icon.Source!).PixelSize.Width).IsGreaterThanOrEqualTo((int)(icon.Bounds.Width * largestScale));
    }

    [Test]
    public async Task UpdateButton_EachStep_InstallsUpdateAfterRevitCloses(CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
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
        _updates.Restart(revitVersion: 2027);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(actions).IsEquivalentTo(["Download", "Install"], CollectionOrdering.Matching);
            await Assert.That(versionBeforeRestart).IsEqualTo("1.0.0");
            await Assert.That($"{_updates.InstalledProduct.Version}").IsEqualTo("1.1.0");
        }
    }

    [Test]
    public async Task UpdateButton_Check_PreservesPositionsOfLinks(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var positionsBeforeCheck = FindPositions(window);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };

        // Act
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(FindPositions(window)).IsEqualTo(positionsBeforeCheck);
            await Assert.That(Find<ProgressBar>(window, "CheckProgress")).Member(static progress => progress.IsEffectivelyVisible, static isVisible => isVisible.IsTrue()).And.Member(static progress => progress.IsIndeterminate, static isIndeterminate => isIndeterminate.IsTrue());
            await Assert.That(window.FindVisible<Skeleton>()).IsEmpty();
            await Assert.That(Find<Button>(window, "UpdateButton").IsEffectivelyEnabled).IsFalse();
        }
    }

    [Test]
    public async Task UpdateButton_CheckAfterFailure_PreservesPositionsOfLinks(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Error = ResponseError.Connection };
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);
        var positionsBeforeCheck = FindPositions(window);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };

        // Act
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);

        // Assert
        await Assert.That(FindPositions(window)).IsEqualTo(positionsBeforeCheck).Because("the text of the failure has several lines");
        await Assert.That(Find<TextBlock>(window, "UpdateDescription").Opacity).IsEqualTo(0);
    }

    [Test]
    public async Task UpdateButton_DamagedFile_OffersDownloadAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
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
        ConnectedDesktop.Settle();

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
    [Arguments(WindowTheme.Light, 1200)]
    [Arguments(WindowTheme.Dark, 1200)]
    [Arguments(WindowTheme.Light, 800)]
    public async Task Releases_EachElement_IsReadable(WindowTheme theme, double width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = theme });
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width, height: 2400);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Act
        await ShowNotesAsync(window, EachElement, cancellationToken);

        // Assert
        var area = window.GetPlace(Find<Control>(window, "ReleaseArea"));

        // The transparent character behind a check box is the text for the clipboard
        var texts = TextContrast.Measure(window).Where(static text => text.Text.Trim() is not ("☑" or "☐"));
        using (Assert.Multiple())
        {
            await Assert.That(texts.Where(static text => text.Ratio < (text.IsIcon ? 3 : 4.5))).IsEmpty();
            await Assert.That(FindNotes(window).SelectMany(static notes => notes.GetVisualDescendants()).OfType<Control>().Where(static control => control.IsEffectivelyVisible && control.FindAncestorOfType<ScrollViewer>() is { Name: "NotesView" }).Where(control => window.GetPlace(control).Right > area.Right + 1)).IsEmpty();
        }
    }

    [Test]
    [Arguments(1400, true)]
    [Arguments(800, false)]
    public async Task Releases_WidthOfWindow_SelectsPlaceOfVersion(double width, bool isBeside, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width, height: 700);

        // Act
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        await window.WaitAsync(() => FindNotes(window) is { Count: > 0 } notes && notes.All(static text => !text.IsRendering), cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        var column = window.GetPlace(FindFirstVersion(window));
        var notes = window.GetPlace(FindNotes(window)[0]);
        using (Assert.Multiple())
        {
            await Assert.That(column.Right <= notes.Left).IsEqualTo(isBeside);
            await Assert.That(column.Bottom <= notes.Top).IsEqualTo(!isBeside);
        }
    }

    [Test]
    public async Task Releases_ScrollThroughLongNotes_PreserveVisibleVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width: 1400, height: 700);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        await window.WaitAsync(() => FindNotes(window) is { Count: > 0 } notes && notes.All(static text => !text.IsRendering), cancellationToken);
        ConnectedDesktop.Settle();
        var version = FindFirstVersion(window);
        var place = window.GetPlace(version);
        var notes = window.GetPlace(FindNotes(window)[0]);

        // Act
        Find<ScrollViewer>(window, "NotesView").Offset = new Vector(0, 600);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.GetPlace(FindNotes(window)[0]).Top).IsEqualTo(notes.Top - 600).Within(1);
        await Assert.That(window.GetPlace(version)).IsEqualTo(place);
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
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(view.Offset.Y).IsGreaterThan(0);
        await Assert.That(table.Offset).IsEqualTo(default(Vector));
    }

    [Test]
    public async Task Releases_FirstRequest_ShowSkeleton(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };

        // Another version of Revit has no stored releases
        _updates.Restart(revitVersion: 2026);
        using var desktop = await StartAsync(cancellationToken);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Find<Control>(window, "ReleaseSkeleton").IsEffectivelyVisible).IsTrue();
            await Assert.That(Find<Control>(window, "UpdateBox").GetVisualDescendants().OfType<Skeleton>()).IsEmpty();
            await Assert.That(FindReleases(window)).IsEmpty();
        }
    }

    [Test]
    [Arguments(720, 480)]
    [Arguments(1200, 800)]
    [Arguments(1920, 1080)]
    [Arguments(3840, 2160)]
    public async Task Releases_FirstRequest_FillVisibleHeightWithSkeleton(double width, double height, CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };
        _updates.Restart(revitVersion: 2026);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);

        // Act
        window.Resize(width, height);
        ConnectedDesktop.Settle();

        // Assert
        var view = Find<ScrollViewer>(window, "NotesView");
        using (Assert.Multiple())
        {
            await Assert.That(FindSkeletonBottom(window)).IsGreaterThanOrEqualTo(window.GetPlace(view).Bottom);
            await Assert.That(view.Extent.Height).IsEqualTo(view.Viewport.Height).Because("a list that is loading has no scroll bar");
        }
    }

    [Test]
    public async Task Releases_ResizeDuringRequest_FillVisibleHeightWithSkeleton(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };
        _updates.Restart(revitVersion: 2026);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        var view = Find<ScrollViewer>(window, "NotesView");
        List<(double Missing, double Hidden)> heights = [];

        // Act
        foreach (var (width, height) in new[] { (1200, 480), (1200, 1600), (720, 1600), (1200, 600) })
        {
            window.Resize(width, height);
            ConnectedDesktop.Settle();
            heights.Add((Math.Max(0, window.GetPlace(view).Bottom - FindSkeletonBottom(window)), view.Extent.Height - view.Viewport.Height));
        }

        // Assert
        await Assert.That(heights).IsEquivalentTo(Enumerable.Repeat((0d, 0d), 4));
    }

    [Test]
    [Arguments(720)]
    [Arguments(1200)]
    public async Task Releases_Response_AppearInPlaceOfSkeleton(double width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width, height: 800);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { Delay = TimeSpan.FromHours(1) };
        _updates.ClearCache();
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);
        var skeletonPlace = FindFirstPlace(window, "ReleaseSkeleton");

        // Act
        _server.Settings = new GitHubSettings();
        _updates.ClearCache();
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        var releasePlace = FindFirstPlace(window, "ReleaseList");
        using (Assert.Multiple())
        {
            await Assert.That(releasePlace.Position).IsEqualTo(skeletonPlace.Position);
            await Assert.That(releasePlace.Width).IsEqualTo(skeletonPlace.Width);
            await Assert.That(Find<ScrollViewer>(window, "NotesView").Offset).IsEqualTo(default(Vector));
        }
    }

    [Test]
    public async Task Releases_RequestAfterRestart_ShowStoredNotes(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = _server.Settings with { Delay = TimeSpan.FromHours(1) };
        _updates.Restart(revitVersion: 2027);
        using var desktop = await StartAsync(cancellationToken);

        // Act
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await window.WaitAsync(() => FindReleases(window).Count > 0, cancellationToken);
        ConnectedDesktop.Settle();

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
        _updates.Restart(revitVersion: 2026);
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
        ConnectedDesktop.Settle();
        var notes = FindNotes(window);
        var about = (AboutViewModel)window.ViewModel.GetSection(Section.About);
        var checkedAt = about.Update.State.CheckedAt;

        // Act
        Click(window, "UpdateButton");
        await window.WaitAsync(() => about.Update.State.CheckedAt > checkedAt, cancellationToken);
        ConnectedDesktop.Settle();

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
        _updates.ClearCache();
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);
        var isSkeletonVisible = Find<Control>(window, "ReleaseSkeleton").IsEffectivelyVisible;
        var releasesDuringCheck = FindReleases(window);
        _server.Settings = new GitHubSettings();
        _updates.ClearCache();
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
    public async Task Links_PointerOver_HaveSameCompleteFill(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var buttons = Find<Control>(window, "LinkList").GetVisualDescendants().OfType<Button>().ToArray();
        List<(double Left, double Right, bool IsPointerOver, bool IsComplete, bool HasRoundCorners)> fills = [];

        // Act
        foreach (var button in buttons)
        {
            window.MouseMove(window.GetPlace(button).Center);
            ConnectedDesktop.Settle();
            var place = window.GetPlace(button);
            var clips = button.GetVisualAncestors().OfType<Control>().Where(static control => control.ClipToBounds).Select(window.GetPlace);
            fills.Add((place.Left, place.Right, button.IsPointerOver, clips.All(clip => clip.Left <= place.Left && clip.Right >= place.Right), button.CornerRadius.TopLeft > 0));
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(fills).Count().IsEqualTo(5);
            await Assert.That(fills.Distinct()).HasSingleItem().Because("each link has the same fill as Third-Party Software");
            await Assert.That(fills[0]).Member(static fill => fill.IsPointerOver, static value => value.IsTrue()).And.Member(static fill => fill.IsComplete, static value => value.IsTrue()).And.Member(static fill => fill.HasRoundCorners, static value => value.IsTrue());
        }
    }

    [Test]
    public async Task Releases_InstalledUpdate_HasStatus(CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
        await _updates.Contract.DownloadAsync(cancellationToken);
        await WaitForServiceAsync(UpdateStage.Ready, cancellationToken);
        await _updates.Contract.InstallAsync(cancellationToken);

        // Act
        _updates.Restart(revitVersion: 2027);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width: 1200, height: 12000);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(FindReleases(window)).IsEquivalentTo(["1.1.0 Installed", "1.0.0 ", "0.9.0 ", "0.8.0 ", "0.7.0 ", "0.6.0 "], CollectionOrdering.Matching);
    }

    [Test]
    public async Task SectionMenu_NewVersion_HasDotAndTip(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var dotCountBefore = window.FindVisible<InfoBadge>().Count();

        // Act
        await OfferUpdateAsync(cancellationToken);
        await window.WaitAsync(() => window.ViewModel.HasUpdate, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        var item = window.FindVisible<InfoBadge>().Single().FindAncestorOfType<ListBoxItem>()!;
        using (Assert.Multiple())
        {
            await Assert.That(dotCountBefore).IsEqualTo(0);
            await Assert.That($"{item.DataContext}").IsEqualTo("About");
            await Assert.That(ToolTip.GetTip(item)).IsEqualTo("About: version 1.1.0 is available");
        }
    }

    [Test]
    public async Task SectionMenu_NewVersion_HasDotInWindowOfEachDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        await desktop.OpenTwoWindowsAsync(cancellationToken);

        // Act
        await OfferUpdateAsync(cancellationToken);
        await ConnectedDesktop.WaitAsync(() => desktop.Windows.All(static window => window.ViewModel.HasUpdate), cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(desktop.Windows.Select(static window => window.FindVisible<InfoBadge>().Count())).IsEquivalentTo([1, 1]);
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
        ConnectedDesktop.Settle();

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

        // The result of the check moves the button
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Act
        Click(window, "SoftwareButton");
        var dialogs = window.FindVisible<ContentDialog>().ToArray();
        window.FindVisible<Button>().Single(static button => button.Name is "PART_CloseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(dialogs).HasSingleItem();
        await Assert.That(window.FindVisible<ContentDialog>()).IsEmpty();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _updates.Dispose();
        _server.Dispose();
    }

    private Task<ConnectedDesktop> StartAsync(CancellationToken cancellationToken)
    {
        return ConnectedDesktop.StartAsync(cancellationToken, addin: new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLoggerFactory.Instance, _updates));
    }

    private static StackPanel FindFirstVersion(MainWindow window)
    {
        return (StackPanel)Find<ItemsControl>(window, "ReleaseList").GetVisualDescendants().OfType<StickyDecorator>().First().Child!;
    }

    private async Task OfferUpdateAsync(CancellationToken cancellationToken)
    {
        // A running check ignores the next one
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { HasNewVersion = true };
        await _updates.Contract.CheckAsync(cancellationToken);
        await WaitForServiceAsync(UpdateStage.Available, cancellationToken);
    }

    private async Task WaitForServiceAsync(UpdateStage stage, CancellationToken cancellationToken)
    {
        while ((await _updates.Contract.GetStateAsync(cancellationToken)).Stage != stage)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }

    private static async Task<MainWindow> OpenSectionAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.About);

        return window;
    }

    private static async Task WaitForStageAsync(MainWindow window, UpdateStage stage, CancellationToken cancellationToken)
    {
        var about = (AboutViewModel)window.ViewModel.GetSection(Section.About);
        await window.WaitAsync(() => about.Update.State.Stage == stage, cancellationToken);
        ConnectedDesktop.Settle();
    }

    private static double FindSkeletonBottom(MainWindow window)
    {
        return Find<Control>(window, "ReleaseSkeleton").GetSelfAndVisualDescendants().OfType<DockPanel>().Max(release => window.GetPlace(release).Bottom);
    }

    private static Rect FindFirstPlace(MainWindow window, string name)
    {
        return window.GetPlace(Find<Control>(window, name).GetVisualDescendants().OfType<StickyDecorator>().First());
    }

    private static IReadOnlyList<string> FindReleases(MainWindow window)
    {
        return [.. Find<ItemsControl>(window, "ReleaseList").Items.OfType<Release>().Select(static release => $"{release.Name} {release.Status}")];
    }

    private static async Task ShowNotesAsync(MainWindow window, string notes, CancellationToken cancellationToken)
    {
        Find<ItemsControl>(window, "ReleaseList").ItemsSource = new[] { new Release(new UpdateRelease { Name = "1.0.0", Notes = notes, PublishedAt = DateTimeOffset.UnixEpoch, PageUrl = "https://example.com/1.0.0" }) };
        ConnectedDesktop.Settle();
        await window.WaitAsync(() => FindNotes(window).All(static notes => !notes.IsRendering), cancellationToken);
        ConnectedDesktop.Settle();
    }

    private static IReadOnlyList<MarkdownTextBlock> FindNotes(MainWindow window)
    {
        return [.. window.GetVisualDescendants().OfType<MarkdownTextBlock>()];
    }

    private static IReadOnlyList<string> FindStatuses(MainWindow window)
    {
        return [.. Find<ItemsControl>(window, "ReleaseList").GetVisualDescendants().OfType<Badge>().Where(badge => badge.IsEffectivelyVisible).Select(badge => $"{badge.Content}")];
    }

    private static (double Button, double Environment, double Links) FindPositions(MainWindow window)
    {
        return (FindTop(window, "UpdateButton"), FindTop(window, "EnvironmentList"), FindTop(window, "SoftwareButton"));
    }

    private static double FindTop(MainWindow window, string name)
    {
        return Find<Control>(window, name).TranslatePoint(default, window)!.Value.Y;
    }

    private static TControl Find<TControl>(MainWindow window, string name) where TControl : Control
    {
        return window.GetVisualDescendants().OfType<TControl>().Single(control => control.Name == name);
    }

    private static void Click(MainWindow window, string name)
    {
        window.Click(Find<Button>(window, name));
    }
}
