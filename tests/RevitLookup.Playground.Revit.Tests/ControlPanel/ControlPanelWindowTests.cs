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
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPanelWindowTests : IAsyncDisposable
{
    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private ControlPanelViewModel ViewModel => _emulator.GetService<ControlPanelViewModel>();

    private ControlPanelWindow Window => _emulator.GetService<ControlPanelWindow>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    [Arguments("RevitLookup", "RevitLookup 1.0.0", "Process ID")]
    [Arguments("Documents", "Snowdon Towers Sample Architectural.rvt", "Random events")]
    [Arguments("Revit", "Autodesk Revit 2027", "Member delay")]
    [Arguments("Updates", "RevitLookup is up to date", "Release cache")]
    public async Task Show_EachTab_ContainsItsHeaderAndCards(string tabName, string expectedTitle, string expectedCard)
    {
        // Act
        Window.ShowTab(tabName);
        var title = Window.Header.Title;
        var texts = Window.Texts;
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo(expectedTitle);
            await Assert.That(texts).Contains(expectedTitle).And.Contains(expectedCard);
            await Assert.That(Window.Title).IsEqualTo("Autodesk Revit 2027");
        }
    }

    [Test]
    public async Task Show_SmallestWindow_HasTabsOfEqualWidth()
    {
        // Arrange
        Window.Width = Window.MinWidth;

        // Act
        Window.Show();
        Dispatcher.UIThread.RunJobs();
        var widths = Window.FindVisible<SegmentedItem>().Select(static tab => tab.Bounds.Width).ToArray();
        Window.Close();

        // Assert
        await Assert.That(widths).Count().IsEqualTo(4);
        await Assert.That(widths.Distinct()).Count().IsEqualTo(1);
    }

    [Test]
    [MatrixDataSource]
    public async Task Show_EachWidth_CutsOffNothing([Matrix("RevitLookup", "Documents", "Revit", "Updates")] string tabName, [Matrix(560, 650, 1400)] int width, [Matrix(false, true)] bool isEverythingOn)
    {
        // Arrange
        Window.Width = width;
        ViewModel.Updates.InstalledVersion = ViewModel.Updates.Versions[1];

        if (isEverythingOn)
        {
            SwitchOnEverything();
        }

        // Act
        Window.ShowTab(tabName);
        var header = Window.GetBounds(Window.Header);
        var allBounds = Window.FindVisible<Control>()
            .Where(static control => control is Button or ComboBox or ToggleSwitch or ListBoxItem or TextBlock or SymbolIcon)
            .Where(static control => control.FindAncestorOfType<ScrollBar>() is null)
            .Select(Window.GetBounds)
            .ToArray();
        var clippedTexts = Window.FindVisible<TextBlock>()
            .Where(static textBlock => textBlock.TextLayout.Width > textBlock.Bounds.Width + 1 || textBlock.TextLayout.Height > textBlock.Bounds.Height + 1 || textBlock.TextLayout.TextLines.Any(static line => line.HasCollapsed))
            .Select(static textBlock => textBlock.Text)
            .ToArray();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(header.Width).IsEqualTo(Math.Min(width - 2 * 29, 708)).Because("the island has a margin of 8 and a border of 1, the header has a margin of 20, and a page of the settings is 708 wide");
            await Assert.That(allBounds).All(bounds => bounds.Left >= 0 && bounds.Right <= width);
            await Assert.That(allBounds.Where(bounds => bounds.Top > header.Top)).All(bounds => bounds.Left >= header.Left && bounds.Right <= header.Right);
            await Assert.That(clippedTexts).IsEmpty();
        }
    }

    [Test]
    public async Task Show_SwitchedOnDelays_HasDotInsideEachTabOfSameWidth()
    {
        // Arrange
        const string revitState = "Switched on: open dialog, active command, 2 delays, 5 errors";
        const string updatesState = "Switched on: 2 delays, 2 errors";
        Window.Width = Window.MinWidth;
        Window.Show();
        Dispatcher.UIThread.RunJobs();
        var boundsWithoutDots = GetTabBounds();
        var statusesWithoutDots = GetTabStatuses();

        // Act
        SwitchOnEverything();
        Dispatcher.UIThread.RunJobs();
        var bounds = GetTabBounds();
        var dots = Window.FindVisible<InfoBadge>().Select(dot => (Name: ControlPanelExtensions.GetName(dot), Bounds: Window.GetBounds(dot))).ToArray();
        var statuses = GetTabStatuses();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(bounds).IsEquivalentTo(boundsWithoutDots, CollectionOrdering.Matching);
            await Assert.That(dots.Select(static dot => dot.Name!)).IsEquivalentTo([revitState, updatesState], CollectionOrdering.Matching);
            await Assert.That(bounds[2].Contains(dots[0].Bounds)).IsTrue();
            await Assert.That(bounds[3].Contains(dots[1].Bounds)).IsTrue();
            await Assert.That(statusesWithoutDots).All(static status => status is null);
            await Assert.That(statuses).IsEquivalentTo([null, null, revitState, updatesState], CollectionOrdering.Matching);
        }

        Rect[] GetTabBounds() => [.. Window.FindVisible<SegmentedItem>().Select(Window.GetBounds)];

        string?[] GetTabStatuses() => [.. Window.FindVisible<SegmentedItem>().Select(static tab => ControlAutomationPeer.CreatePeerForElement(tab).GetItemStatus())];
    }

    [Test]
    [Arguments("Documents", 0)]
    [Arguments("RevitLookup", 1)]
    public async Task Show_Header_AlignsStateAndTitle(string tabName, int expectedIconCount)
    {
        // Arrange
        Window.ShowTab(tabName);

        // Act
        var title = Window.FindVisible<TextBlock>().First(textBlock => textBlock.Text == Window.Header.Title);
        var state = Window.FindVisible<TextBlock>().Single(textBlock => textBlock.Text == Window.Header.State && textBlock.FindAncestorOfType<PageHeader>() is not null);
        var icons = state.GetVisualParent()!.GetVisualChildren().OfType<SymbolIcon>().Where(static icon => icon.IsVisible).ToArray();
        var stateLeft = Window.GetBounds(icons is [var icon] ? icon : state).Left;
        var titleLeft = Window.GetBounds(title).Left;
        Window.Close();

        // Assert
        await Assert.That(icons).Count().IsEqualTo(expectedIconCount);
        await Assert.That(stateLeft).IsEqualTo(titleLeft);
    }

    [Test]
    [Arguments("RevitLookup")]
    [Arguments("Documents")]
    [Arguments("Revit")]
    [Arguments("Updates")]
    public async Task Show_EachTab_HasDifferentIconOnEachCard(string tabName)
    {
        // Act
        Window.ShowTab(tabName);
        var tabIcons = Window.FindVisible<SegmentedItem>().Select(static item => (item.Icon as SymbolIcon)?.Symbol).Take(4).ToArray();
        var cardIcons = Window.FindVisible<SettingsCard>().Select(static card => (card.HeaderIcon as SymbolIcon)?.Symbol).ToArray();
        Window.Close();

        // Assert
        await Assert.That(tabIcons).DoesNotContain((Symbol?)null).And.HasDistinctItems();
        await Assert.That(cardIcons).DoesNotContain((Symbol?)null).And.HasDistinctItems();
    }

    [Test]
    public async Task Press_ArrowKey_OpensNextTab()
    {
        // Arrange
        Window.ShowTab("RevitLookup");

        // Act
        Window.Press(PhysicalKey.ArrowRight);
        var title = Window.Header.Title;
        Window.Close();

        // Assert
        await Assert.That(title).IsEqualTo("Snowdon Towers Sample Architectural.rvt");
    }

    [Test]
    public async Task Press_ArrowKeyAtLastOptionOfList_ShowsSameTab()
    {
        // Arrange
        Window.ShowTab("Revit");
        Window.Choose("Version", "2027");

        // Act
        Window.Press(PhysicalKey.ArrowDown);
        var title = Window.Header.Title;
        Window.Close();

        // Assert
        await Assert.That(title).IsEqualTo("Autodesk Revit 2027");
    }

    [Test]
    [Arguments("RevitLookup")]
    [Arguments("Documents")]
    [Arguments("Revit")]
    [Arguments("Updates")]
    public async Task Press_TabKey_FocusesEachControl(string tabName)
    {
        // Arrange
        ViewModel.Updates.InstalledVersion = ViewModel.Updates.Versions[1];
        Window.ShowTab(tabName);

        // A list has one stop, and the arrow keys change its selection
        var expectedControls = Window.FindVisible<Control>()
            .Where(static control => control is Button or ComboBox or ToggleSwitch or ListBox or Segmented or SelectableTextBlock && control.IsEffectivelyEnabled && control.TemplatedParent is null)
            .Where(static control => control is not SettingsCard { IsClickEnabled: false })
            .ToArray();
        var focusedControls = new List<Control>();

        // Act
        for (var control = GetFocusedControl(); !focusedControls.Contains(control); control = GetFocusedControl())
        {
            focusedControls.Add(control);
            Window.Press(PhysicalKey.Tab);
        }

        Window.Close();

        // Assert
        await Assert.That(focusedControls).IsEquivalentTo(expectedControls);

        Control GetFocusedControl()
        {
            var focusedElement = (Control)Window.FocusManager!.GetFocusedElement()!;

            return focusedElement is ListBoxItem item ? item.FindAncestorOfType<SelectingItemsControl>()! : focusedElement;
        }
    }

    [Test]
    [Arguments("Revit", "Reset", "Version")]
    [Arguments("Updates", "Reset", "Restart Revit")]
    [Arguments("Updates", "Restart Revit", "Latest version")]
    public async Task Press_EnterKeyOnDisappearingButton_FocusesNextControl(string tabName, string buttonName, string expectedName)
    {
        // Arrange
        ViewModel.Updates.InstalledVersion = ViewModel.Updates.Versions[1];
        SwitchOnEverything();
        Window.ShowTab(tabName);
        var button = Window.FindButton(buttonName);
        button.Focus(NavigationMethod.Tab);

        // Act
        Window.Press(PhysicalKey.Enter);
        var isButtonVisible = button.IsEffectivelyVisible;
        var focus = GetFocus();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isButtonVisible).IsFalse();
            await Assert.That(focus).IsEqualTo((expectedName, true));
        }
    }

    [Test]
    public async Task Show_ThemeOfRevitChanges_ChangesThemeOfPanel()
    {
        // Arrange
        Window.Show();

        // Act
        ViewModel.Revit.Theme = ThemeOption.Dark;
        var darkTheme = Window.ActualThemeVariant;
        ViewModel.Revit.Theme = ThemeOption.Light;
        var lightTheme = Window.ActualThemeVariant;
        Window.Close();

        // Assert
        await Assert.That(darkTheme).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(lightTheme).IsEqualTo(ThemeVariant.Light);
    }

    [Test]
    public async Task Show_SystemThemeChanges_ChangesThemeOfRevit()
    {
        // Arrange
        var revit = Session.Addin.Revit;
        Window.Show();

        // Act
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var darkTheme = revit.Theme;
        ViewModel.Revit.Theme = ThemeOption.Light;
        var selectedTheme = revit.Theme;
        ViewModel.Revit.Theme = ThemeOption.System;
        Application.Current.RequestedThemeVariant = ThemeVariant.Default;
        var lightTheme = revit.Theme;
        Window.Close();
        Application.Current.RequestedThemeVariant = ThemeVariant.Dark;
        var themeAfterClosing = revit.Theme;
        Application.Current.RequestedThemeVariant = ThemeVariant.Default;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(darkTheme).IsEqualTo(RevitTheme.Dark);
            await Assert.That(selectedTheme).IsEqualTo(RevitTheme.Light);
            await Assert.That(lightTheme).IsEqualTo(RevitTheme.Light);
            await Assert.That(themeAfterClosing).IsEqualTo(RevitTheme.Light);
        }
    }

    [Test]
    [Arguments(560)]
    [Arguments(1400)]
    public async Task Show_Message_HasWidthOfCardsAndMovesNoCard(int width)
    {
        // Arrange
        Window.Width = width;
        ViewModel.Revit.ShouldRejectTransactions = true;
        Window.ShowTab("Documents");
        var boundsBefore = GetGroupBounds();

        // Act
        ViewModel.Documents.RenumberDoorsCommand.Execute(null);
        var boundsWithMessage = GetGroupBounds();
        var messageBounds = Window.GetBounds(Window.FindVisible<InfoBar>().Single());
        Window.Click(Window.FindVisible<InfoBar>().Single().GetVisualDescendants().OfType<Button>().Single(static button => button.IsEffectivelyVisible));
        var boundsAfterClosing = GetGroupBounds();
        var messagesAfterClosing = Window.FindVisible<InfoBar>().ToArray();
        var focus = GetFocus();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((messageBounds.Left, messageBounds.Right)).IsEqualTo((boundsBefore[0].Left, boundsBefore[0].Right));
            await Assert.That(messageBounds.Bottom).IsLessThan(Window.Height);
            await Assert.That(boundsWithMessage).IsEquivalentTo(boundsBefore, CollectionOrdering.Matching);
            await Assert.That(boundsAfterClosing).IsEquivalentTo(boundsBefore, CollectionOrdering.Matching);
            await Assert.That(messagesAfterClosing).IsEmpty();
            await Assert.That(focus).IsEqualTo(("Documents", false));
        }

        Rect[] GetGroupBounds()
        {
            Dispatcher.UIThread.RunJobs();

            return [.. Window.FindVisible<SettingsGroup>().Select(Window.GetBounds)];
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Pick_RequestOfWindow_ShowsMessageOnEachTab([Matrix("RevitLookup", "Documents", "Revit", "Updates")] string tabName, [Matrix("Pick", "Cancel")] string answer, CancellationToken cancellationToken)
    {
        // Arrange
        Window.ShowTab(tabName);
        var startedPick = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Session.Addin.Selection.PickChanged += (_, _) => startedPick.TrySetResult();
        var pick = Session.Addin.CreateCommandContracts().Selection!.PickAsync(new PickObjectRequest { PickKind = PickKind.Edge }, cancellationToken);
        await startedPick.Task.WaitAsync(cancellationToken);

        // Act
        Dispatcher.UIThread.RunJobs();
        var message = Window.FindVisible<SettingsCard>().Single(static card => card.Classes.Contains("message"));
        var texts = (message.Header, message.Description);
        var title = Window.Header.Title;
        Window.Click(message.GetVisualDescendants().OfType<Button>().Single(button => button.Content as string == answer));
        var result = await pick;
        Dispatcher.UIThread.RunJobs();
        var isMessageVisible = message.IsEffectivelyVisible;
        var focus = GetFocus();
        Window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEqualTo(("Pick an edge", "RevitLookup waits for a click in the model"));
            await Assert.That(title).IsNotNull();
            await Assert.That(result.ObjectId is not null).IsEqualTo(answer == "Pick");
            await Assert.That(isMessageVisible).IsFalse();
            await Assert.That(focus).IsEqualTo((tabName, false));
        }
    }

    private (string? Name, bool IsVisible)? GetFocus()
    {
        return Window.FocusManager!.GetFocusedElement() is Control control ? (ControlPanelExtensions.GetName(control), control.Classes.Contains(":focus-visible")) : null;
    }

    private void SwitchOnEverything()
    {
        ViewModel.Revit.Delay = TimeSpan.FromSeconds(1);
        ViewModel.Revit.MaximumMemberDelay = TimeSpan.FromSeconds(1);
        ViewModel.Revit.IsDialogOpen = true;
        ViewModel.Revit.IsCommandActive = true;
        ViewModel.Revit.ShouldRejectTransactions = true;
        ViewModel.Revit.ShouldFailReading = true;
        ViewModel.Revit.ShouldFailDrawing = true;
        ViewModel.Revit.ShouldCancelSaves = true;
        ViewModel.Revit.ShouldFailExports = true;
        ViewModel.Updates.Delay = TimeSpan.FromSeconds(10);
        ViewModel.Updates.Error = ResponseError.RequestLimit;
        ViewModel.Updates.InstallationTime = TimeSpan.FromSeconds(10);
        ViewModel.Updates.InstallationError = InstallationError.OtherPublisher;
    }
}
