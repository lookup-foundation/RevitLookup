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
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SectionLayoutTests
{
    [Test]
    public async Task IsRightPaneVisible_WidthChanges_HasChoiceForEachWidth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var isVisibleInWideWindow = window.Layout.IsRightPaneVisible;

        // Act
        window.Resize(width: 900, height: 800);
        var isVisibleInNarrowWindow = window.Layout.IsRightPaneVisible;
        window.Press(PhysicalKey.F4);
        window.Resize(width: 1200, height: 800);
        window.Press(PhysicalKey.F4);
        var isVisibleAfterKey = window.Layout.IsRightPaneVisible;
        window.Resize(width: 900, height: 800);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisibleInWideWindow).IsTrue();
            await Assert.That(isVisibleInNarrowWindow).IsFalse();
            await Assert.That(isVisibleAfterKey).IsFalse();
            await Assert.That(window.Layout.IsRightPaneVisible).IsTrue();
        }
    }

    [Test]
    public async Task IsRightPaneVisible_HiddenBeforeRestart_IsHiddenInEachSection(CancellationToken cancellationToken)
    {
        // Arrange
        string settings;
        using (var desktop = await ConnectedDesktop.StartAsync(cancellationToken))
        {
            var window = await desktop.RequestWindowAsync(cancellationToken);
            window.Resize(width: 1200, height: 800);
            window.Press(PhysicalKey.F4);
            settings = await File.ReadAllTextAsync(GetSettingsPath(desktop), cancellationToken);
        }

        // Act
        using var restartedDesktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetSettingsPath(desktop))!);
            File.WriteAllText(GetSettingsPath(desktop), settings);
        });
        var restartedWindow = await restartedDesktop.RequestWindowAsync(cancellationToken);
        restartedWindow.Resize(width: 1200, height: 800);
        restartedWindow.Open(Section.Model);
        var isVisibleInModel = restartedWindow.Layout.IsRightPaneVisible;
        restartedWindow.Open(Section.Application);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisibleInModel).IsFalse();
            await Assert.That(restartedWindow.Layout.IsRightPaneVisible).IsFalse();
        }
    }

    [Test]
    public async Task IsRightPaneVisible_ChoiceInNarrowWindow_DoesNotChangeSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 900, height: 800);

        // Act
        window.Press(PhysicalKey.F4);
        window.Press(PhysicalKey.F4);

        // Assert
        await Assert.That(File.Exists(GetSettingsPath(desktop))).IsFalse();
        window.Resize(width: 1200, height: 800);
        await Assert.That(window.Layout.IsRightPaneVisible).IsTrue();
    }

    [Test]
    public async Task IsRightPaneVisible_NarrowestWindow_PreservesMinimumOfEachIsland(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(window.MinWidth, window.MinHeight);

        // Act
        window.Press(PhysicalKey.F4);

        // Assert
        var islands = window.FindIslands();

        await Assert.That(islands).Count().IsEqualTo(3);
        await Assert.That(islands.Select(island => island.Width)).All(width => width >= 170);
        await Assert.That(islands[^1].Right).IsEqualTo(window.MinWidth - 4);
    }

    [Test]
    [Arguments(800, 170, 170)]
    [Arguments(900, 226, 214)]
    [Arguments(1000, 277, 263)]
    public async Task IsRightPaneVisible_OpenInNarrowWindow_HasWidthForValues(double width, double leftPaneWidth, double rightPaneWidth, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width, height: 800);
        var widthsBefore = window.FindIslands().Select(island => island.Width).ToArray();

        // Act
        window.Press(PhysicalKey.F4);
        var widthsWithRightPane = window.FindIslands().Select(island => Math.Round(island.Width)).ToArray();
        window.Press(PhysicalKey.F4);

        // Assert
        await Assert.That(widthsBefore).Count().IsEqualTo(2);
        await Assert.That(widthsWithRightPane).IsEquivalentTo([leftPaneWidth, 400, rightPaneWidth], CollectionOrdering.Matching);
        await Assert.That(window.FindIslands().Select(island => island.Width)).IsEquivalentTo(widthsBefore, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Splitter_ArrowKeys_ChangeWidthOfIsland(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var width = window.FindIslands()[0].Width;
        window.FindVisible<GridSplitter>().First().Focus();

        // Act
        window.Press(PhysicalKey.ArrowLeft);
        var changedWidth = window.FindIslands()[0].Width;
        window.Open(Section.About);
        window.Open(Section.Model);

        // Assert
        await Assert.That(changedWidth).IsLessThan(width);
        await Assert.That(window.FindIslands()[0].Width).IsEqualTo(changedWidth);
    }

    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    public async Task Splitter_LongestWayInEachDirection_PreservesMinimumOfEachIsland(int splitterIndex, bool hasKeyboard, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var splitter = window.Layout.FindVisible<GridSplitter>().Where(splitter => splitter.ResizeDirection is GridResizeDirection.Columns).OrderBy(splitter => window.GetPlace(splitter).X).ElementAt(splitterIndex);

        // Act
        window.MoveSplitter(splitter, new Vector(-1200, 0), hasKeyboard);
        var islandsAtLeft = window.FindIslands();
        window.MoveSplitter(splitter, new Vector(1200, 0), hasKeyboard);
        var islandsAtRight = window.FindIslands();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(islandsAtLeft[splitterIndex].Width).IsLessThan(islandsAtRight[splitterIndex].Width);

            foreach (var islands in new[] { islandsAtLeft, islandsAtRight })
            {
                await Assert.That(islands).Count().IsEqualTo(3);
                await Assert.That(islands.Select(island => island.Width)).All(width => width >= 170);
                await Assert.That(islands[^1].Right).IsEqualTo(1200 - 4);
            }
        }
    }

    [Test]
    public async Task FocusSearch_ControlAndF_FocusesSearchOfSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var searchBox = new TextBox();
        window.Layout.Tools = searchBox;
        window.Layout.SearchBox = searchBox;
        ConnectedDesktop.Settle();

        // Act
        window.Press(PhysicalKey.F, RawInputModifiers.Control);

        // Assert
        await Assert.That(searchBox.IsFocused).IsTrue();
    }

    [Test]
    public async Task Header_WidthOfLeftPane_IsCompleteOrAbsent(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Layout.Header = "Header of the section";
        window.Resize(width: 800, height: 560);
        var header = FindLeftPaneHeader(window);

        // Act
        var completeWidth = header.Bounds.Width;
        window.Press(PhysicalKey.F4);
        var isVisibleBesideRightPane = window.GetPlace(header.FindAncestorOfType<ContentPresenter>()!).Width > 0;
        window.Press(PhysicalKey.F4);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(completeWidth).IsGreaterThan(0);
            await Assert.That(isVisibleBesideRightPane).IsFalse();
            await Assert.That(window.GetPlace(header.FindAncestorOfType<ContentPresenter>()!).Width).IsGreaterThanOrEqualTo(completeWidth);
        }
    }

    [Test]
    [Arguments(Section.Model)]
    [Arguments(Section.Application)]
    [Arguments(Section.Reference)]
    [Arguments(Section.Settings)]
    [Arguments(Section.About)]
    public async Task Header_NarrowWindow_IsComplete(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);
        window.Resize(width: 800, height: 560);

        // Assert
        var header = FindLeftPaneHeader(window);
        await Assert.That(header.Bounds.Width).IsGreaterThan(0);
        await Assert.That(window.GetPlace(header.FindAncestorOfType<ContentPresenter>()!).Width).IsEqualTo(header.DesiredSize.Width);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Header_EachSection_IsNameInMenu(bool isDocumentOpen, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        if (!isDocumentOpen)
        {
            desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        }

        var window = await desktop.RequestWindowAsync(cancellationToken);
        var headers = new List<string>();
        var names = new List<string>();

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);
            headers.Add(window.Layout.FindVisible<TextBlock>().Single(static text => text.TemplatedParent is SectionLayout).Text!);
            names.Add(window.SectionMenu.SelectedItem!.Header);
        }

        // Assert
        await Assert.That(names).IsEquivalentTo(["Model", "Application", "Reference", "Modules", "Revit.ini", "Settings", "About"], CollectionOrdering.Matching);
        await Assert.That(headers).IsEquivalentTo(names, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Template_EachRegion_RendersContent(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        var template = new FuncDataTemplate<string>(static (name, _) => new Border { Tag = name });

        // Act
        window.Content = new SectionLayout
        {
            LeftPane = "LeftPane",
            LeftPaneTemplate = template,
            LeftPaneTools = "LeftPaneTools",
            LeftPaneToolsTemplate = template,
            Tools = "Tools",
            ToolsTemplate = template,
            RightPane = "RightPane",
            RightPaneTemplate = template
        };
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.FindVisible<Border>().Select(static border => border.Tag).OfType<string>()).IsEquivalentTo(["LeftPane", "LeftPaneTools", "Tools", "RightPane"]);
    }

    private static TextBlock FindLeftPaneHeader(MainWindow window)
    {
        return (TextBlock)window.Layout.GetVisualDescendants().OfType<SearchToolbar>().Single(static toolbar => toolbar.Name is "PART_LeftPaneToolbar").Header!;
    }

    private static string GetSettingsPath(ConnectedDesktop desktop)
    {
        return Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "Details.json");
    }
}
