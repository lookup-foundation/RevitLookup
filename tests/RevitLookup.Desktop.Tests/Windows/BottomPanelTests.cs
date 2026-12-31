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
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Reference;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.BottomPanel;
using RevitLookup.Desktop.Workspace;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class BottomPanelTests
{
    [Test]
    public async Task Toggle_EventsButton_ShowsPanelInEachSectionWithMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Click(window.FindTab("Events")!);
        var place = window.FindIslands()[^1];
        var view = window.FindVisible<EventsView>().Single();

        foreach (var section in Enum.GetValues<Section>())
        {
            // Act
            window.Open(section);

            // Assert
            using (Assert.Multiple())
            {
                if (section is Section.Model or Section.Application or Section.Reference)
                {
                    await Assert.That(place.Height).IsEqualTo(288);
                    await Assert.That(window.FindIslands()[^1]).IsEqualTo(place).Because($"the section is {section}");
                    await Assert.That(window.FindVisible<EventsView>().Single()).IsEqualTo(view).Because($"the section is {section}");
                }
                else
                {
                    await Assert.That(window.FindVisible<StatusBarView>()).IsEmpty().Because($"the section is {section}");
                    await Assert.That(window.FindVisible<EventsView>()).IsEmpty().Because($"the section is {section}");
                }
            }
        }
    }

    [Test]
    [Arguments(Section.Model)]
    [Arguments(Section.Application)]
    [Arguments(Section.Reference)]
    public async Task Toggle_OpenPanel_ClosesIt(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(section);
        var islands = window.FindIslands();

        // Act
        window.Click(window.FindTab("Events")!);
        var islandCount = window.FindIslands().Count;
        window.Click(window.FindTab("Events")!);

        // Assert
        await Assert.That(islandCount).IsEqualTo(islands.Count + 1);
        await Assert.That(window.FindIslands()).IsEquivalentTo(islands, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(Section.Reference)]
    [Arguments(Section.Settings)]
    public async Task ShowSection_ScrolledEvents_PreservesPositionAndSelection(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        for (var save = 0; save < 20; save++)
        {
            desktop.Addin.Events.SaveDocument(isCanceled: false);
        }

        await window.WaitForEventsAsync(count: 40, cancellationToken);
        events.SelectedRow = events.Rows[25];
        window.BottomTable.ScrollIntoView(events.Rows[25], column: null);
        await window.WaitForEventsAsync(count: 40, cancellationToken);
        var place = window.GetPlace(window.FindTableRow(events.Rows[25]));

        // Act
        window.Open(section);
        window.Open(Section.Application);

        // Assert
        await Assert.That(window.GetPlace(window.FindTableRow(events.Rows[25]))).IsEqualTo(place);
        await Assert.That(events.SelectedRow).IsEqualTo(events.Rows[25]);
    }

    [Test]
    public async Task OnKeyDown_HiddenPanelHadFocus_ChangesSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        window.ClickTableRow(events.Rows[0]);
        var hasFocus = window.PanelIsland.IsKeyboardFocusWithin;

        // Act
        window.Press(PhysicalKey.Digit7, RawInputModifiers.Control);
        ConnectedDesktop.Settle();
        var section = window.ViewModel.Section;
        var hasFocusInAbout = window.PanelIsland.IsKeyboardFocusWithin;
        window.Press(PhysicalKey.Digit1, RawInputModifiers.Control);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hasFocus).IsTrue();
            await Assert.That(section).IsEqualTo(Section.About);
            await Assert.That(hasFocusInAbout).IsFalse();
            await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Model);
        }
    }

    [Test]
    public async Task ProfilerButton_EachSection_IsVisibleWithMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var sections = new List<Section>();

        // Act
        foreach (var section in Enum.GetValues<Section>())
        {
            window.Open(section);

            if (window.FindTab("Profiler") is not null)
            {
                sections.Add(section);
            }
        }

        // Assert
        await Assert.That(sections).IsEquivalentTo([Section.Model, Section.Application]);
    }

    [Test]
    public async Task ProfilerButton_ModelWithoutDocument_IsHidden(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var isVisibleWithDocument = window.FindTab("Profiler") is not null;

        // Act
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await window.WaitAsync(() => !window.ViewModel.Explorer!.HasDocument, cancellationToken);

        // Assert
        await Assert.That(isVisibleWithDocument).IsTrue();
        await Assert.That(window.FindTab("Profiler")).IsNull();
    }

    [Test]
    public async Task ProfilerButton_OpenIdentifier_ShowsMembersOfItsObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.OpenReferenceAsync(cancellationToken);

        // Act
        await window.OpenMembersAsync("BuiltInCategory.OST_Walls", cancellationToken);
        window.Click(window.FindTab("Profiler")!);
        var profiler = (ProfilerViewModel)window.FindVisible<ProfilerView>().Single().DataContext!;
        await window.WaitAsync(() => profiler.Members.Count > 0, cancellationToken);
        window.Press(PhysicalKey.Backspace);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Reference.IsInspecting).IsFalse();
            await Assert.That(window.FindTab("Profiler")).IsNull();
            await Assert.That(window.FindVisible<ProfilerView>()).IsEmpty();
        }
    }

    [Test]
    public async Task ShowSection_OpenComparison_HidesItsStatusUntilReturn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var statusCount = window.FindVisible<InspectorStatusView>().Count();

        // Act
        window.Open(Section.Settings);
        var hiddenStatusCount = window.FindVisible<InspectorStatusView>().Count();
        window.Open(Section.Model);

        // Assert
        await Assert.That(statusCount).IsEqualTo(1);
        await Assert.That(hiddenStatusCount).IsEqualTo(0);
        await Assert.That(window.FindVisible<InspectorStatusView>()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task ShowSection_OpenProfiler_HidesItUntilReturn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        var profiler = window.OpenProfiler();
        profiler.Sort(ProfilerColumn.Member);
        window.BottomTable.ScrollIntoView(profiler.Members[40], column: null);
        ConnectedDesktop.Settle();
        var place = window.GetPlace(window.FindTableRow(profiler.Members[40]));

        // Act
        window.Open(Section.Settings);
        var islandCount = window.FindIslands().Count;
        window.Open(Section.Application);
        var revitProfiler = window.FindVisible<ProfilerView>().Single().DataContext;
        window.Open(Section.Model);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(islandCount).IsEqualTo(2);
            await Assert.That(revitProfiler).IsNotEqualTo(profiler);
            await Assert.That(window.FindVisible<ProfilerView>().Single().DataContext).IsEqualTo(profiler);
            await Assert.That(profiler.SortColumn).IsEqualTo(ProfilerColumn.Member);
            await Assert.That(window.GetPlace(window.FindTableRow(profiler.Members[40]))).IsEqualTo(place);
        }
    }

    [Test]
    [Arguments(true, Section.Model)]
    [Arguments(false, Section.Application)]
    public async Task Open_EventInReference_ShowsItsMembers(bool hasDocument, Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Reference);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        if (!hasDocument)
        {
            desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        }

        await window.WaitAsync(() => ((WorkspaceViewModel)window.ViewModel.GetSection(Section.Model)).Explorer.HasDocument == hasDocument, cancellationToken);
        await window.WaitForEventsAsync(hasDocument ? 2 : 3, cancellationToken);
        var savingRow = events.Rows.Single(row => row.Name is "DocumentSaving");

        // Act
        window.ClickTableRow(savingRow, count: 2);
        await window.WaitAsync(() => window.Inspector.CurrentStep is not null, cancellationToken);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(section);
        await Assert.That(window.Inspector.CurrentStep!.Target.Name).IsEqualTo("DocumentSaving");
    }

    [Test]
    public async Task Splitter_Drag_ChangesHeightAndSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 900);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.Settle();
        var place = window.GetPlace(window.PanelSplitter).Center;

        // Act
        window.MouseDown(place, MouseButton.Left);
        window.MouseMove(place - new Point(0, 60), RawInputModifiers.LeftMouseButton);
        window.MouseUp(place - new Point(0, 60), MouseButton.Left);
        ConnectedDesktop.Settle();
        window.Open(Section.Application);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindIslands()[^1].Height).IsEqualTo(348);
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(desktop.Folders.RoamingPath, "2027", "Settings", "BottomPanel.json"), cancellationToken)).Contains("348");
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Splitter_LongestWayInEachDirection_PreservesMinimumOfEachIsland(bool hasKeyboard, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.Settle();
        var splitter = window.PanelSplitter;

        // Act
        window.MoveSplitter(splitter, new Vector(0, -800), hasKeyboard);
        var islandsAtTop = window.FindIslands();
        window.MoveSplitter(splitter, new Vector(0, 800), hasKeyboard);
        var islandsAtBottom = window.FindIslands();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(islandsAtTop.Concat(islandsAtBottom).Select(island => island.Height)).All(height => height >= 170);
            await Assert.That(islandsAtTop[^1].Height).IsGreaterThan(islandsAtBottom[^1].Height);
            await Assert.That(islandsAtTop[^1].Bottom).IsEqualTo(islandsAtBottom[^1].Bottom);
        }
    }

    [Test]
    public async Task Resize_SmallestWindow_PreservesMinimumOfEachIsland(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.BottomPanel.Height = 600;
        window.BottomPanel.OpenTab = BottomPanelTab.Events;

        // Act
        window.Resize(window.MinWidth, window.MinHeight);
        var islands = window.FindIslands();
        window.Resize(width: 1200, height: 1100);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(islands.Select(island => island.Height)).All(height => height >= 170);
            await Assert.That(islands[^1].Bottom).IsLessThanOrEqualTo(window.MinHeight);
            await Assert.That(window.FindIslands()[^1].Height).IsEqualTo(600).Because("the window has place for the height of the settings again");
        }
    }
}
