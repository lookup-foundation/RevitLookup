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

using System.Globalization;
using Avalonia;
using Avalonia.Input;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.BottomPanel.Profiler;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Workspace;
using RevitLookup.Desktop.Tests.BottomPanel.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Sections.Reference;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.BottomPanel;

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

        // Act
        window.Click(window.FindTab("Events")!);
        var isVisibleAfterClick = window.FindVisible<EventsView>().Any();
        window.Click(window.FindTab("Events")!);

        // Assert
        await Assert.That(isVisibleAfterClick).IsTrue();
        await Assert.That(window.FindVisible<EventsView>()).IsEmpty();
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
        var visibleRows = window.VisibleTableRows;

        // Act
        window.Open(section);
        window.Open(Section.Application);

        // Assert
        await Assert.That(visibleRows).Contains(events.Rows[25]);
        await Assert.That(window.VisibleTableRows).IsEquivalentTo(visibleRows, CollectionOrdering.Matching);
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
        ConnectedDesktop.RunJobs();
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
    [Arguments(true, new[] { Section.Model, Section.Application })]
    [Arguments(false, new[] { Section.Application })]
    public async Task ProfilerButton_EachSection_IsVisibleWithMembers(bool hasDocument, Section[] expectedSections, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        if (!hasDocument)
        {
            desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        }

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
        await Assert.That(sections).IsEquivalentTo(expectedSections);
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
        window.BottomTable.ScrollIntoView(profiler.Members[^1], column: null);
        ConnectedDesktop.RunJobs();
        var visibleRows = window.VisibleTableRows;

        // Act
        window.Open(Section.Settings);
        var isVisibleInSettings = window.FindVisible<ProfilerView>().Any();
        window.Open(Section.Application);
        var revitProfiler = window.FindVisible<ProfilerView>().Single().DataContext;
        window.Open(Section.Model);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isVisibleInSettings).IsFalse();
            await Assert.That(revitProfiler).IsNotEqualTo(profiler);
            await Assert.That(window.FindVisible<ProfilerView>().Single().DataContext).IsEqualTo(profiler);
            await Assert.That(profiler.SortColumn).IsEqualTo(ProfilerColumn.Member);
            await Assert.That(visibleRows).Contains(profiler.Members[^1]);
            await Assert.That(window.VisibleTableRows).IsEquivalentTo(visibleRows, CollectionOrdering.Matching);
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
    public async Task Splitter_Drag_WritesHeightToSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 900);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.RunJobs();
        var previousHeight = window.BottomPanel.Height;

        // Act
        window.Drag(window.GetBounds(window.PanelSplitter).Center, new Vector(0, -60));

        // Assert
        var settings = await File.ReadAllTextAsync(Path.Combine(desktop.Folders.RoamingDataPath, "2027", "Settings", "BottomPanel.json"), cancellationToken);

        await Assert.That(window.BottomPanel.Height).IsNotEqualTo(previousHeight);
        await Assert.That(settings).Contains(window.BottomPanel.Height.ToString(CultureInfo.InvariantCulture));
    }
}
