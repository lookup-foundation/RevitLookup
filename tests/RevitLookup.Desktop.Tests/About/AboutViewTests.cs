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
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Logging.Abstractions;
using ProMarkdown.Controls;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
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
    private readonly EmulatedUpdates _updates = new(revitVersion: 2027, TimeProvider.System, NullLogger.Instance);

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

        var versionBeforeRestart = _updates.InstalledVersion;
        _updates.Restart(revitVersion: 2027);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(actions).IsEquivalentTo(["Download", "Install"], CollectionOrdering.Matching);
            await Assert.That(versionBeforeRestart).IsEqualTo("1.0.0");
            await Assert.That(_updates.InstalledVersion).IsEqualTo("1.1.0");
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
        _updates.Delay = TimeSpan.FromHours(1);

        // Act
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Checking, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(FindPositions(window)).IsEqualTo(positionsBeforeCheck);
            await Assert.That(Find<Skeleton>(window, "CheckSkeleton").IsEffectivelyVisible).IsTrue();
            await Assert.That(Find<Button>(window, "UpdateButton").IsEffectivelyEnabled).IsFalse();
        }
    }

    [Test]
    public async Task UpdateButton_DamagedFile_OffersDownloadAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
        _updates.Error = UpdateErrorOption.DamagedFile;
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);
        var failure = (Find<TextBlock>(window, "UpdateTitle").Text, Find<TextBlock>(window, "UpdateDescription").Text);

        // Act
        _updates.Error = UpdateErrorOption.None;
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That(failure).IsEqualTo(("Failed to download version 1.1.0", "The file is damaged. Download it again."));
        await Assert.That(Find<TextBlock>(window, "UpdateTitle").Text).IsEqualTo("Version 1.1.0 is ready to install");
    }

    [Test]
    public async Task UpdateButton_WithoutNetwork_ShowsFailureUntilConnectionReturns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        _updates.Error = UpdateErrorOption.Connection;
        Click(window, "UpdateButton");
        await WaitForStageAsync(window, UpdateStage.Failed, cancellationToken);
        var failure = (Find<TextBlock>(window, "UpdateTitle").Text, Find<Button>(window, "UpdateButton").Content);

        // Act
        _updates.Error = UpdateErrorOption.None;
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
        _updates.HasNewVersion = true;
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(releasesBefore).IsEquivalentTo(["1.0.0 Installed", "0.9.0 "], CollectionOrdering.Matching);
            await Assert.That(FindReleases(window)).IsEquivalentTo(["1.1.0 Available", "1.0.0 Installed", "0.9.0 "], CollectionOrdering.Matching);
            await Assert.That(FindStatuses(window)).IsEquivalentTo(["Available", "Installed"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Releases_ExpandedRelease_CreatesOnlyItsText(CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);
        var expanders = Find<ItemsControl>(window, "ReleaseList").GetVisualDescendants().OfType<Expander>().ToArray();
        var isExpandedAfterOpening = expanders.Select(static expander => expander.IsExpanded).ToArray();
        var textsAfterOpening = FindNotes(window);

        // Act
        Expand(expanders[1], isExpanded: true);
        var texts = FindNotes(window);
        Expand(expanders[1], isExpanded: false);
        Expand(expanders[1], isExpanded: true);
        var textsAfterSecondExpansion = FindNotes(window);
        Expand(expanders[2], isExpanded: true);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isExpandedAfterOpening).IsEquivalentTo([true, false, false], CollectionOrdering.Matching);
            await Assert.That(textsAfterOpening.Single().Markdown).IsEqualTo(EmulatedNotes.Create("1.1.0"));
            await Assert.That(texts).Count().IsEqualTo(2).Because("the text of each release takes time");
            await Assert.That(texts[1].Markdown).IsEqualTo(EmulatedNotes.CreateShort("1.0.0"));
            await Assert.That(textsAfterSecondExpansion.SequenceEqual(texts)).IsTrue();
            await Assert.That(window.FindVisible<TextBlock>().Count(static text => text.Text is "No release notes")).IsEqualTo(1);
        }
    }

    [Test]
    [Arguments(WindowTheme.Light, 1200)]
    [Arguments(WindowTheme.Dark, 1200)]
    [Arguments(WindowTheme.Light, 800)]
    public async Task Releases_EachElement_IsReadable(WindowTheme theme, double width, CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
        using var desktop = await StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = theme });
        var window = await OpenSectionAsync(desktop, cancellationToken);
        window.Resize(width, height: 3000);
        await WaitForStageAsync(window, UpdateStage.Available, cancellationToken);

        // Act
        await window.WaitAsync(() => FindNotes(window).All(static text => !text.IsRendering), cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        var notes = FindNotes(window).Single();
        var place = window.GetPlace(notes);

        // The transparent character behind a check box is the text for the clipboard
        var texts = TextContrast.Measure(window).Where(static text => text.Text.Trim() is not ("☑" or "☐"));
        using (Assert.Multiple())
        {
            await Assert.That(texts.Where(static text => text.Ratio < (text.IsIcon ? 3 : 4.5))).IsEmpty();
            await Assert.That(notes.GetVisualDescendants().OfType<Control>().Where(static control => control.IsEffectivelyVisible).Where(control => window.GetPlace(control).Right > place.Right + 1)).IsEmpty();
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
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(FindReleases(window)).IsEquivalentTo(["1.1.0 Installed", "1.0.0 ", "0.9.0 "], CollectionOrdering.Matching);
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
    public async Task Copy_Facts_PutsReportOnClipboard(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await StartAsync(cancellationToken);
        var window = await OpenSectionAsync(desktop, cancellationToken);
        await WaitForStageAsync(window, UpdateStage.Latest, cancellationToken);
        var copyItem = (MenuItem)Find<ItemsControl>(window, "FactList").ContextMenu!.Items.Single()!;

        // Act
        copyItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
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
    }

    private Task<ConnectedDesktop> StartAsync(CancellationToken cancellationToken)
    {
        return ConnectedDesktop.StartAsync(cancellationToken, addin: new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLogger.Instance, _updates));
    }

    private async Task OfferUpdateAsync(CancellationToken cancellationToken)
    {
        // A running check ignores the next one
        await WaitForServiceAsync(UpdateStage.Latest, cancellationToken);
        _updates.HasNewVersion = true;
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

    private static IReadOnlyList<string> FindReleases(MainWindow window)
    {
        return [.. Find<ItemsControl>(window, "ReleaseList").Items.OfType<Release>().Select(static release => $"{release.Name} {release.Status}")];
    }

    private static IReadOnlyList<MarkdownTextBlock> FindNotes(MainWindow window)
    {
        return [.. window.GetVisualDescendants().OfType<MarkdownTextBlock>()];
    }

    private static void Expand(Expander expander, bool isExpanded)
    {
        expander.IsExpanded = isExpanded;
        ConnectedDesktop.Settle();
    }

    private static IReadOnlyList<string> FindStatuses(MainWindow window)
    {
        return [.. Find<ItemsControl>(window, "ReleaseList").GetVisualDescendants().OfType<Badge>().Where(badge => badge.IsEffectivelyVisible).Select(badge => $"{badge.Content}")];
    }

    private static (double Button, double Facts, double Links) FindPositions(MainWindow window)
    {
        return (FindTop(window, "UpdateButton"), FindTop(window, "FactList"), FindTop(window, "SoftwareButton"));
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
