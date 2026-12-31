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
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Navigation;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MainWindowTests
{
    /// <summary>
    ///     The smallest contrast of a text by the success criterion 1.4.3 of WCAG 2.2.
    /// </summary>
    private const double MinTextContrast = 4.5;

    /// <summary>
    ///     The smallest contrast of an icon by the success criterion 1.4.11 of WCAG 2.2.
    /// </summary>
    private const double MinIconContrast = 3;

    [Test]
    [MethodDataSource(nameof(GetSections))]
    public async Task Section_WidthOf900_FitsIntoWindow(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Resize(width: 900, height: 700);
        window.Open(section);

        // Assert
        // The cell of a table and a path trim a long text
        var texts = window.FindVisible<TextBlock>().Where(text => !string.IsNullOrEmpty(text.VisibleText) && text.FindAncestorOfType<DataGridCell>() is null).ToArray();
        var contentWidth = window.FindIslands()[window.Layout.LeftPane is null ? 0 : 1].Width;

        using (Assert.Multiple())
        {
            await Assert.That(window.FindIslands().Select(island => island.Right)).All(right => right <= 900);
            await Assert.That(contentWidth).IsGreaterThanOrEqualTo(400);
            await Assert.That(window.Layout.LeftPane is not null && window.Layout.RightPane is not null && window.Layout.IsRightPaneVisible).IsFalse();
            await Assert.That(texts.Where(text => text.TextTrimming != TextTrimming.PathSegmentEllipsis && text.TextLayout.TextLines.Any(line => line.HasCollapsed)).Select(text => text.VisibleText)).IsEmpty();
            await Assert.That(texts.Where(text => window.GetPlace(text).Right > 900).Select(text => text.VisibleText)).IsEmpty();
        }
    }

    [Test]
    [MethodDataSource(nameof(GetSections))]
    public async Task Section_DocumentOpensAndCloses_ShowsContentWithoutError(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(section);
        var states = new List<(string Title, int InfoBarCount, bool HasDocumentMessage)>();

        // Act
        await RecordStateAsync(isDocumentOpen: false);
        var document = desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        await RecordStateAsync(isDocumentOpen: true);
        desktop.Addin.Revit.CloseDocument(document);
        await RecordStateAsync(isDocumentOpen: false);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(states).All(static state => state.InfoBarCount == 0);
            await Assert.That(states.Select(static state => state.HasDocumentMessage)).IsEquivalentTo([section is Section.Model, false, section is Section.Model], CollectionOrdering.Matching);
            await Assert.That(window.ViewModel.Section).IsEqualTo(section);
            await Assert.That(window.FindIslands()).IsNotEmpty();
        }

        async Task RecordStateAsync(bool isDocumentOpen)
        {
            await window.WaitAsync(() => window.ViewModel.Title.Text.Contains("Snowdon", StringComparison.Ordinal) == isDocumentOpen, cancellationToken);
            ConnectedDesktop.Settle();
            states.Add((window.ViewModel.Title.Text, window.FindVisible<InfoBar>().Count(), window.FindVisible<EmptyState>().Any(static state => state.Header is "No open document")));
        }
    }

    [Test]
    public async Task Projects_OpenActivateAndClose_WindowRemainsConnected(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var revit = desktop.Addin.Revit;
        var session = desktop.GetService<RevitSession>();
        var firstProject = revit.Session.ActiveDocument!;
        var window = await desktop.RequestWindowAsync(cancellationToken, firstProject.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        var secondProject = revit.OpenDocument(ModelSize.Medium);
        await WaitForProjectsAsync(secondProject.Name, firstProject, secondProject);
        var emptyProject = revit.OpenDocument(ModelSize.Empty);
        await WaitForProjectsAsync(emptyProject.Name, firstProject, secondProject, emptyProject);
        revit.ActivateDocument(firstProject);
        await WaitForProjectsAsync(firstProject.Name, firstProject, secondProject, emptyProject);
        revit.CloseDocument(firstProject);
        await WaitForProjectsAsync(emptyProject.Name, emptyProject, secondProject);
        revit.CloseDocument(emptyProject);
        await WaitForProjectsAsync(secondProject.Name, secondProject);
        revit.CloseDocument(secondProject);
        await window.WaitAsync(() => window.FindVisible<EmptyState>().Any(static state => state.Header is "No open document"), cancellationToken);
        var lastProject = revit.OpenDocument(ModelSize.Medium);
        await WaitForProjectsAsync(lastProject.Name, lastProject);
        await desktop.RequestWindowAsync(cancellationToken, lastProject.Walls[1]);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Windows).IsEquivalentTo([window]);
            await Assert.That(window.IsVisible).IsTrue();
            await Assert.That(desktop.GetService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested).IsFalse();
            await Assert.That(window.GetMember("Id").Text).IsEqualTo($"{lastProject.Walls[1].Id}");
        }

        Task WaitForProjectsAsync(string activeName, params SampleDocument[] projects) => window.WaitAsync(() => session.State.Documents.Any(document => document.IsActive && document.Name == activeName) && window.Explorer.Tree.Root.Children.Select(static row => row.Name).SequenceEqual(projects.Select(static project => project.Name)), cancellationToken);
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Section_Theme_HasReadableTexts(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Drawer.IsOpen = true;

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = theme });

        // Assert
        foreach (var section in GetSections())
        {
            window.Open(section);
            var texts = TextContrast.Measure(window);

            await Assert.That(texts).IsNotEmpty();
            await Assert.That(texts.Where(text => text.Ratio < (text.IsIcon ? MinIconContrast : MinTextContrast))).IsEmpty().Because($"the section is {section}");
        }
    }

    [Test]
    public async Task Section_EachSection_HasIslandsOnOneLine(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var tops = new List<double>();
        var bottomCounts = new List<int>();

        // Act
        foreach (var section in GetSections())
        {
            window.Open(section);
            tops.AddRange(window.FindIslands().Select(island => island.Top));
            bottomCounts.Add(window.FindIslands().Select(island => island.Bottom).Distinct().Count());
        }

        // Assert
        await Assert.That(tops.Distinct()).HasSingleItem();
        await Assert.That(bottomCounts).All(count => count == 1).Because("only a section with a footer has shorter islands");
        await Assert.That(tops).Count().IsGreaterThan(GetSections().Count());
    }

    [Test]
    [MethodDataSource(nameof(GetSections))]
    public async Task Section_PlaceAboveIslands_MovesWindow(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);

        // Assert
        var islands = window.FindIslands();
        var tools = window.Layout.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible && window.GetPlace(button).Bottom <= islands[0].Top);

        using (Assert.Multiple())
        {
            await Assert.That(islands.Select(island => window.GetRole(new Point(island.Center.X, islands[0].Top - 4)))).All(role => role is WindowDecorationsElementRole.TitleBar);
            await Assert.That(tools.Select(button => window.GetRole(window.GetPlace(button).Center))).All(role => role is WindowDecorationsElementRole.User);
            await Assert.That(window.GetRole(islands[0].Center)).IsNotEqualTo(WindowDecorationsElementRole.TitleBar);
        }
    }

    [Test]
    public async Task Section_AnotherSectionAndBack_PreservesDetailsAndWidth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        window.Open(Section.Modules);
        window.Press(PhysicalKey.F4);
        var layout = window.Layout;

        // Act
        window.Open(Section.Reference);
        var isRightPaneVisibleInReference = window.Layout.IsRightPaneVisible;
        window.Open(Section.Modules);

        // Assert
        await Assert.That(isRightPaneVisibleInReference).IsTrue();
        await Assert.That(window.Layout).IsSameReferenceAs(layout);
        await Assert.That(window.Layout.IsRightPaneVisible).IsFalse();
    }

    [Test]
    [Arguments(PhysicalKey.Digit1, Section.Model)]
    [Arguments(PhysicalKey.Digit2, Section.Application)]
    [Arguments(PhysicalKey.Digit3, Section.Reference)]
    [Arguments(PhysicalKey.Digit4, Section.Modules)]
    [Arguments(PhysicalKey.Digit5, Section.RevitIni)]
    [Arguments(PhysicalKey.Digit6, Section.Settings)]
    [Arguments(PhysicalKey.Digit7, Section.About)]
    public async Task OnKeyDown_ControlAndDigit_OpensSection(PhysicalKey key, Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(section is Section.Model ? Section.About : Section.Model);

        // Act
        window.Press(key, RawInputModifiers.Control);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(section);
        await Assert.That(window.SectionMenu.SelectedItem!.Parameter).IsEqualTo(section);
    }

    [Test]
    public async Task OnKeyDown_F4_HidesAndShowsDetails(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);

        // Act
        window.Press(PhysicalKey.F4);
        var islandsWithoutDetails = window.FindIslands();
        window.Press(PhysicalKey.F4);
        var islands = window.FindIslands();

        // Assert
        await Assert.That(islandsWithoutDetails).Count().IsEqualTo(2);
        await Assert.That(islands).Count().IsEqualTo(3);
        await Assert.That(islandsWithoutDetails[^1].Right).IsEqualTo(islands[^1].Right);
    }

    [Test]
    public async Task OnKeyDown_Escape_PreservesWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);

        // Assert
        await Assert.That(window.IsVisible).IsTrue();
    }

    [Test]
    public async Task OnKeyDown_ArrowInMenu_OpensNextSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.FindVisible<ListBoxItem>().Single(item => item.DataContext is NavigationItem { Parameter: Section.Model }).Focus(NavigationMethod.Tab);

        // Act
        window.Press(PhysicalKey.ArrowDown);
        window.Press(PhysicalKey.Enter);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Application);
    }

    [Test]
    public async Task OnKeyDown_Tab_VisitsEachControl(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(static settings => settings with { DecimalDigitCount = 2 });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Settings);
        var visitedControls = new HashSet<IInputElement>();

        // Act
        window.Press(PhysicalKey.Tab);
        while (window.FocusManager!.GetFocusedElement() is { } control && visitedControls.Add(control))
        {
            window.Press(PhysicalKey.Tab);
        }

        // Assert
        var buttons = window.FindVisible<Button>().Where(button => button is { TemplatedParent: not TreeViewItem } and not SettingsCard && !button.GetVisualAncestors().OfType<ScrollBar>().Any());

        using (Assert.Multiple())
        {
            await Assert.That(buttons.Where(button => !visitedControls.Contains(button)).Select(button => button.Name ?? $"{button.Content}")).IsEmpty();
            await Assert.That(visitedControls.OfType<ListBoxItem>()).Count().IsGreaterThanOrEqualTo(3);
        }
    }

    [Test]
    [MethodDataSource(nameof(GetSections))]
    public async Task Section_IconButton_HasNameAndTip(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);

        // Assert
        // A stack panel and a grid put a text beside the icon
        var iconButtons = window.FindVisible<Button>().Where(button => button is not (SettingsCard or RepeatButton) && button.Content is not (null or string or StackPanel or Grid)).ToArray();

        await Assert.That(iconButtons).IsNotEmpty();
        await Assert.That(iconButtons).All(button => !string.IsNullOrEmpty(AutomationProperties.GetName(button)) && ToolTip.GetTip(button) is string);
    }

    [Test]
    [Arguments(false, "Show the names of the sections")]
    [Arguments(true, "Hide the names of the sections")]
    public async Task Drawer_PaneButton_DescribesNextAction(bool isOpen, string expectedTip, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Drawer.IsOpen = isOpen;
        ConnectedDesktop.Settle();

        // Assert
        var button = window.FindVisible<ToggleButton>().Single(button => button.Name is "PART_CompactPaneToggle");

        await Assert.That(AutomationProperties.GetName(button)).IsEqualTo("Section names");
        await Assert.That(ToolTip.GetTip(button)).IsEqualTo(expectedTip);
    }

    [Test]
    public async Task Title_DocumentCloses_NamesRevitOnly(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var title = window.Title;
        var documentName = desktop.Addin.Revit.Session.ActiveDocument!.Name;

        // Act
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await ConnectedDesktop.WaitAsync(() => window.Title != title, cancellationToken);

        // Assert
        await Assert.That(title).IsEqualTo($"{documentName} - RevitLookup");
        await Assert.That(window.Title).IsEqualTo("Revit 2027 - RevitLookup");
    }

    [Test]
    public async Task Title_DocumentIsSavedUnderOtherName_ChangesName(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var session = desktop.GetService<RevitSession>();

        // Act
        session.Update(session.State with { Documents = [session.State.Documents[0] with { Name = "Tower.rvt" }] });
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Title).IsEqualTo("Tower.rvt - RevitLookup");
    }

    public static IEnumerable<Section> GetSections()
    {
        return Enum.GetValues<Section>();
    }
}
