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

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Navigation;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Windows;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class LookupWindowTests
{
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

        Task WaitForProjectsAsync(string activeName, params SampleDocument[] projects)
        {
            return window.WaitAsync(() => session.State.Documents.Any(document => document.IsActive && document.Name == activeName) && window.Explorer.Tree.Root.Children.Select(static row => row.Name).SequenceEqual(projects.Select(static project => project.Name)), cancellationToken);
        }
    }

    [Test]
    [MethodDataSource(nameof(GetSections))]
    public async Task Header_NameAndButtons_MoveWindowAndReceiveClicks(Section section, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.Open(section);
        var header = window.Layout.FindVisible<Border>().Where(static border => border.Classes.Contains("strip")).ToArray();
        var name = header.SelectMany(static part => part.FindVisible<TextBlock>()).Single(static text => text.TemplatedParent is SectionLayout);
        var buttons = header.SelectMany(static part => part.FindVisible<Button>());

        // The button of a new entry receives no clicks until the window reads Revit.ini
        await window.WaitAsync(() => buttons.Select(window.GetRole).All(static role => role is WindowDecorationsElementRole.User), cancellationToken);

        // Assert
        await Assert.That(window.GetRole(name)).IsEqualTo(WindowDecorationsElementRole.TitleBar);
        await Assert.That(buttons.Select(window.GetRole)).All(static role => role is WindowDecorationsElementRole.User);
    }

    [Test]
    public async Task Section_AnotherSectionAndBack_PreservesDetails(CancellationToken cancellationToken)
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
    [Arguments(true)]
    [Arguments(false)]
    public async Task OnKeyDown_F6AndF7WithoutSelectedRow_SelectsAndShowsObjectOfTree(bool isMenu, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.CurrentStep!.SelectedRow = null;
        var control = isMenu ? window.FindVisible<ListBoxItem>().Single(static item => item.DataContext is NavigationItem { Parameter: Section.Model }) : (Control)window.RowList;
        control.Focus(NavigationMethod.Tab);

        // Act
        window.Press(PhysicalKey.F6);
        await window.Explorer.SelectInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);
        window.Press(PhysicalKey.F7);
        await window.Explorer.ShowInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Addin.Selection.SelectedElements).IsEquivalentTo([desktop.Walls[0]]);
            await Assert.That(desktop.Requests!.Count("selection/select")).IsEqualTo(1);
            await Assert.That(desktop.Requests.Count("selection/show")).IsEqualTo(1);
        }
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
        while (window.FocusManager.GetFocusedElement() is { } control && visitedControls.Add(control))
        {
            window.Press(PhysicalKey.Tab);
        }

        // Assert
        var buttons = window.FindVisible<Button>().Where(button => button is { TemplatedParent: not (TreeViewItem or Slider) } and not SettingsCard && !button.GetVisualAncestors().OfType<ScrollBar>().Any());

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
        await Polling.WaitUntilAsync(() => window.Title != title, cancellationToken);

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
        session.UpdateState(session.State with { Documents = [session.State.Documents[0] with { Name = "Tower.rvt" }] });
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(window.Title).IsEqualTo("Tower.rvt - RevitLookup");
    }

    public static IEnumerable<Section> GetSections()
    {
        return Enum.GetValues<Section>();
    }
}
