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

using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests.ControlPanel;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ControlPanelWindowTests : IAsyncDisposable
{
    private const int RibbonIconSize = 32;

    private readonly TestEmulator _emulator = new();

    private DesktopSession Session => _emulator.Session;

    private ControlPanelViewModel ViewModel => _emulator.GetService<ControlPanelViewModel>();

    public ValueTask DisposeAsync()
    {
        return _emulator.DisposeAsync();
    }

    [Test]
    [Arguments(0, "Process ID")]
    [Arguments(1, "Random events")]
    [Arguments(2, "Member delay")]
    [Arguments(3, "New version")]
    public async Task Show_EachTab_ContainsItsCards(int tabIndex, string expectedHeader)
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        window.Show();

        // Act
        window.GetVisualDescendants().OfType<Segmented>().Single().SelectedIndex = tabIndex;
        Dispatcher.UIThread.RunJobs();
        var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(static textBlock => textBlock.Text).ToArray();
        window.Close();

        // Assert
        await Assert.That(texts).Contains(expectedHeader);
        await Assert.That(window.Title).IsEqualTo("Revit 2027");
    }

    [Test]
    public async Task Show_SmallestWindow_HasTabsOfEqualWidth()
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        window.Width = window.MinWidth;

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var tabs = window.GetVisualDescendants().OfType<SegmentedItem>().ToArray();
        var widths = tabs.Select(static tab => tab.Bounds.Width).ToArray();
        var hasWholeTexts = tabs.SelectMany(static tab => tab.GetVisualDescendants().OfType<TextBlock>()).Where(static text => text.Text is "Commands" or "Document" or "Revit" or "GitHub").Select(static text => !text.TextLayout.TextLines[0].HasCollapsed).ToArray();
        window.Close();

        // Assert
        await Assert.That(widths).Count().IsEqualTo(4);
        await Assert.That(widths.Distinct()).Count().IsEqualTo(1);
        await Assert.That(hasWholeTexts).IsEquivalentTo([true, true, true, true]);
    }

    [Test]
    public async Task Show_CommandsTab_HasNamesAndToolTipsOfRibbon(CancellationToken cancellationToken)
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        var buttons = await ReadRibbonButtonsAsync(cancellationToken);

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var commands = window.GetVisualDescendants().OfType<SettingsCard>().Where(static card => card.IsClickEnabled).Select(static card => ($"{card.Header}", $"{card.Description}")).ToArray();
        window.Close();

        // Assert
        await Assert.That(commands.Concat(ViewModel.Commands.Picks.Select(static pick => (pick.Name, pick.Description)))).IsEquivalentTo(buttons.Select(static button => (button.Name, button.ToolTip)), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Show_CommandsTab_HasIconsOfRibbon(CancellationToken cancellationToken)
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        var iconNames = (await ReadRibbonButtonsAsync(cancellationToken)).Where(static button => button.IconName is not null).Select(static button => button.IconName!).ToArray();
        var ribbonIcons = iconNames.ToDictionary(static iconName => iconName, static iconName => Draw(new Image { Source = ReadRibbonIcon(iconName) }));

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var symbols = window.GetVisualDescendants().OfType<SettingsCard>().Where(static card => card.IsClickEnabled).Select(static card => ((SymbolIcon)card.HeaderIcon!).Symbol).ToArray();
        window.Close();

        // The first command has the logo on the ribbon
        var ribbonSymbols = symbols.Skip(1).Concat(ViewModel.Commands.Picks.Select(static pick => pick.Icon));
        var mostSimilarNames = ribbonSymbols.Select(symbol => Draw(new SymbolIcon { FontSize = RibbonIconSize, Symbol = symbol })).Select(picture => ribbonIcons.MinBy(ribbonIcon => GetDifference(ribbonIcon.Value, picture)).Key);

        // Assert
        await Assert.That(mostSimilarNames).IsEquivalentTo(iconNames, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task Show_EachTab_HasDifferentIconOnEachCard(int tabIndex)
    {
        // Arrange
        ViewModel.SelectedTabIndex = tabIndex;
        var window = _emulator.GetService<ControlPanelWindow>();

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var tabIcons = window.GetVisualDescendants().OfType<SegmentedItem>().Select(static item => (item.Icon as SymbolIcon)?.Glyph).ToArray();
        var cardIcons = window.GetVisualDescendants().OfType<SettingsCard>().Where(static card => card.IsEffectivelyVisible).Select(static card => card.HeaderIcon).ToArray();
        window.Close();

        // Assert
        await Assert.That(tabIcons).All(static glyph => !string.IsNullOrEmpty(glyph)).And.HasDistinctItems();
        await Assert.That(cardIcons).All(static icon => icon is SymbolIcon { Glyph.Length: > 0 });
        await Assert.That(cardIcons.OfType<SymbolIcon>().Select(static icon => icon.Symbol)).HasDistinctItems();
    }

    [Test]
    public async Task SelectedPick_OtherObject_ChangesIconOfCard()
    {
        // Arrange
        var commands = ViewModel.Commands;
        var window = _emulator.GetService<ControlPanelWindow>();
        window.Show();

        // Act
        commands.SelectedPick = commands.Picks.Single(static pick => pick.Kind is PickKind.LinkedElement);
        Dispatcher.UIThread.RunJobs();
        var icon = window.GetVisualDescendants().OfType<SettingsCard>().Single(static card => card.Header is "Pick Linked Element").HeaderIcon;
        window.Close();

        // Assert
        await Assert.That(icon).IsTypeOf<SymbolIcon>().And.Member(static symbolIcon => symbolIcon.Symbol, static symbol => symbol.IsEqualTo(Symbol.Link));
    }

    [Test]
    public async Task Show_ThemeOfRevitChanges_ChangesThemeOfPanel()
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        window.Show();

        // Act
        ViewModel.Revit.Theme = ThemeOption.Dark;
        var darkTheme = window.ActualThemeVariant;
        ViewModel.Revit.Theme = ThemeOption.Light;
        var lightTheme = window.ActualThemeVariant;
        window.Close();

        // Assert
        await Assert.That(darkTheme).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(lightTheme).IsEqualTo(ThemeVariant.Light);
    }

    [Test]
    public async Task Show_SystemThemeChanges_ChangesThemeOfRevit()
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        var revit = Session.Addin.Revit;
        window.Show();

        // Act
        Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
        var darkTheme = revit.Theme;
        ViewModel.Revit.Theme = ThemeOption.Light;
        var selectedTheme = revit.Theme;
        ViewModel.Revit.Theme = ThemeOption.System;
        Application.Current.RequestedThemeVariant = ThemeVariant.Default;
        var lightTheme = revit.Theme;
        window.Close();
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
    [Arguments(2023, false)]
    [Arguments(2024, true)]
    public async Task Show_VersionOfRevit_OffersThemes(int version, bool expectedVisibility)
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        ViewModel.Revit.Version = version;
        ViewModel.SelectedTabIndex = 2;

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var comboBox = window.GetVisualDescendants().OfType<ComboBox>().Single(static comboBox => AutomationProperties.GetName(comboBox) == "Theme");
        var selectedText = comboBox.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(static textBlock => textBlock.IsEffectivelyVisible)?.Text;
        window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(comboBox.IsVisible).IsEqualTo(expectedVisibility);
            await Assert.That(selectedText).IsEqualTo(expectedVisibility ? "Sync with OS" : null);
            await Assert.That(ViewModel.Revit.Themes).IsEquivalentTo([ThemeOption.System, ThemeOption.Light, ThemeOption.Dark], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(560)]
    [Arguments(1400)]
    public async Task Show_Message_HasWidthOfCardsAndMovesNoCard(double width)
    {
        // Arrange
        var window = _emulator.GetService<ControlPanelWindow>();
        window.Width = width;
        ViewModel.SelectedTabIndex = 1;
        ViewModel.Revit.ShouldRejectTransactions = true;
        window.Show();
        var boundsBefore = GetGroupBounds();

        // Act
        ViewModel.Document.RenumberDoorsCommand.Execute(null);
        var boundsWithMessage = GetGroupBounds();
        var message = window.GetVisualDescendants().OfType<InfoBar>().Single(static infoBar => infoBar.IsOpen);
        var messageBounds = GetBounds(message);
        ViewModel.Document.CloseRejectionCommand.Execute(null);
        var boundsAfterClosing = GetGroupBounds();
        window.Close();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((messageBounds.Left, messageBounds.Right)).IsEqualTo((boundsBefore[0].Left, boundsBefore[0].Right));
            await Assert.That(messageBounds.Bottom).IsLessThan(window.Height);
            await Assert.That(boundsWithMessage).IsEquivalentTo(boundsBefore, CollectionOrdering.Matching);
            await Assert.That(boundsAfterClosing).IsEquivalentTo(boundsBefore, CollectionOrdering.Matching);
        }

        Rect[] GetGroupBounds()
        {
            Dispatcher.UIThread.RunJobs();

            return [.. window.GetVisualDescendants().OfType<SettingsGroup>().Where(static group => group.IsEffectivelyVisible).Select(GetBounds)];
        }

        Rect GetBounds(Control control) => new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);
    }

    [Test]
    [Arguments(1_000, 100, 1_000, 1_000)]
    [Arguments(0, 1, 0, 1)]
    public async Task MinimumMemberDelay_Change_RaisesSmallerMaximum(int minimum, int previousMaximum, int expectedMinimum, int expectedMaximum)
    {
        // Arrange
        var settings = ViewModel.Revit;
        settings.MaximumMemberDelay = TimeSpan.FromMilliseconds(previousMaximum);

        // Act
        settings.MinimumMemberDelay = TimeSpan.FromMilliseconds(minimum);

        // Assert
        await AssertMemberDelayAsync(expectedMinimum, expectedMaximum);
    }

    [Test]
    [Arguments(10, 100, 10, 10)]
    [Arguments(1_000, 100, 100, 1_000)]
    public async Task MaximumMemberDelay_Change_LowersLargerMinimum(int maximum, int previousMinimum, int expectedMinimum, int expectedMaximum)
    {
        // Arrange
        var settings = ViewModel.Revit;
        settings.MinimumMemberDelay = TimeSpan.FromMilliseconds(previousMinimum);

        // Act
        settings.MaximumMemberDelay = TimeSpan.FromMilliseconds(maximum);

        // Assert
        await AssertMemberDelayAsync(expectedMinimum, expectedMaximum);
    }

    [Test]
    [Arguments(ModelSize.Empty, "0 model elements")]
    [Arguments(ModelSize.Medium, "5,000 model elements")]
    [Arguments(ModelSize.Large, "300,000 model elements")]
    public async Task ModelText_ModelSize_ContainsNumberOfGenerator(ModelSize modelSize, string expectedText)
    {
        // Act
        ViewModel.Revit.ModelSize = modelSize;

        // Assert
        await Assert.That(ViewModel.Revit.ModelText).IsEqualTo(expectedText);
    }

    [Test]
    public async Task RevitSettings_Changes_ApplyToRunningRevit()
    {
        // Arrange
        var settings = ViewModel.Revit;
        var revit = Session.Addin.Revit;

        // Act
        settings.Delay = TimeSpan.FromSeconds(1);
        settings.Theme = ThemeOption.Dark;
        settings.IsDialogOpen = true;
        settings.IsCommandActive = true;
        settings.MaximumMemberDelay = TimeSpan.FromMilliseconds(100);
        settings.MinimumMemberDelay = TimeSpan.FromMilliseconds(10);
        settings.ShouldRejectTransactions = true;
        settings.ShouldFailReading = true;
        settings.ShouldFailDrawing = true;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsSameReferenceAs(revit);
            await Assert.That(revit.Delay).IsEqualTo(TimeSpan.FromSeconds(1));
            await Assert.That(revit.Theme).IsEqualTo(RevitTheme.Dark);
            await Assert.That(revit.IsDialogOpen).IsTrue();
            await Assert.That(revit.IsCommandActive).IsTrue();
            await Assert.That(revit.Session.MemberDelay).IsEqualTo(new MemberDelay { Minimum = TimeSpan.FromMilliseconds(10), Maximum = TimeSpan.FromMilliseconds(100) });
            await Assert.That(revit.Session.ShouldRejectTransactions).IsTrue();
            await Assert.That(revit.Session.ShouldFailReading).IsTrue();
            await Assert.That(revit.ShouldFailDrawing).IsTrue();
        }
    }

    [Test]
    public async Task GitHubSettings_Changes_ApplyToServer(CancellationToken cancellationToken)
    {
        // Arrange
        var settings = ViewModel.GitHub;
        var server = _emulator.GetService<GitHubServer>();
        var expectedSettings = new GitHubSettings { HasNewVersion = true, Delay = TimeSpan.FromSeconds(5), Error = ResponseError.RequestLimit };

        // Act
        settings.HasNewVersion = true;
        settings.Delay = TimeSpan.FromSeconds(5);
        settings.Error = ResponseError.RequestLimit;

        // Assert
        await WaitAsync(() => server.Settings == expectedSettings, cancellationToken);
        await Assert.That(settings.IsDisconnected).IsFalse();
    }

    [Test]
    public async Task GitHubSettings_StoppedServer_ShowsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        var settings = ViewModel.GitHub;
        _emulator.GetService<GitHubServer>().Dispose();

        // Act
        settings.HasNewVersion = true;

        // Assert
        await WaitAsync(() => settings.IsDisconnected, cancellationToken);
    }

    [Test]
    public async Task GitHubSettings_NoResponse_ShowsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        using var client = new GitHubSettingsClient(new Uri($"http://{listener.LocalEndpoint}")) { Timeout = TimeSpan.FromMilliseconds(1) };

        // Act
        using var settings = new GitHubViewModel(Session, client);

        // Assert
        await WaitAsync(() => settings.IsDisconnected, cancellationToken);
    }

    [Test]
    public async Task GitHubSettings_ServerStopsDuringResponse_ShowsMessageUntilNextResponse(CancellationToken cancellationToken)
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, port: 0);
        listener.Start();
        using var client = new GitHubSettingsClient(new Uri($"http://{listener.LocalEndpoint}"));
        using var settings = new GitHubViewModel(Session, client);

        // Act
        await RespondAsync("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 100\r\n\r\n{");
        await WaitAsync(() => settings.IsDisconnected, cancellationToken);
        settings.HasNewVersion = true;
        await RespondAsync("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n");

        // Assert
        await WaitAsync(() => !settings.IsDisconnected, cancellationToken);

        async Task RespondAsync(string response)
        {
            using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
            await using var stream = connection.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes(response), cancellationToken);
            connection.Client.Shutdown(SocketShutdown.Send);

            // The client closes the connection when it receives the end of the response
            await stream.CopyToAsync(Stream.Null, cancellationToken);
        }
    }

    [Test]
    public async Task InstalledVersion_Changes_RequiresRestart(CancellationToken cancellationToken)
    {
        // Arrange
        var settings = ViewModel.GitHub;
        var textBefore = settings.InstalledText;

        // Act
        settings.InstalledVersion = settings.Versions[1];
        settings.InstallationKind = InstallationKind.MultiUser;
        var textAfterChange = settings.InstalledText;
        var runningVersion = await ReadProductVersionAsync();
        ViewModel.Revit.RestartCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var nextVersion = await ReadProductVersionAsync();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textBefore).IsEqualTo("Revit loaded this version at its start.");
            await Assert.That(textAfterChange).IsEqualTo("Restart Revit to load version 1.1.0.");
            await Assert.That(runningVersion).IsEqualTo("1.0.0");
            await Assert.That(settings.InstalledText).IsEqualTo(textBefore);
            await Assert.That(settings.InstallationKind).IsEqualTo(InstallationKind.MultiUser);
            await Assert.That(nextVersion).IsEqualTo("1.1.0");
        }

        return;

        async Task<string> ReadProductVersionAsync() => (await Session.Addin.Session.InitializeAsync(new InitializeRequest { ProtocolVersion = ProtocolVersion.Current, ProductVersion = ProductVersion.Current }, cancellationToken)).ProductVersion;
    }

    [Test]
    public async Task RestartCommand_SelectedVersion_StartsSameRevitAgain()
    {
        // Arrange
        var settings = ViewModel.Revit;
        var revit = Session.Addin.Revit;
        ViewModel.GitHub.HasNewVersion = true;

        // Act
        settings.RestartCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit).IsNotSameReferenceAs(revit);
            await Assert.That(Session.Addin.Revit.Session.RevitVersion).IsEqualTo(settings.Version);
            await Assert.That(ViewModel.GitHub.HasNewVersion).IsTrue();
            await Assert.That($"{ViewModel.GitHub.InstalledVersion}").IsEqualTo("1.0.0");
        }
    }

    [Test]
    [Arguments(2023, ModelSize.Medium, false)]
    [Arguments(2024, ModelSize.Empty, true)]
    public async Task RevitSettings_VersionAndModel_StartRevitAgain(int version, ModelSize modelSize, bool hasThemes)
    {
        // Arrange
        var settings = ViewModel.Revit;
        settings.IsDialogOpen = true;

        // Act
        settings.Version = version;
        settings.ModelSize = modelSize;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(Session.Addin.Revit.Session.RevitVersion).IsEqualTo(version);
            await Assert.That(Session.Addin.Revit.ModelSize).IsEqualTo(modelSize);
            await Assert.That(settings.HasThemes).IsEqualTo(hasThemes);
            await Assert.That(settings.IsDialogOpen).IsFalse();
        }
    }

    [Test]
    public async Task Document_SelectionAndDeletion_FollowRevit()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.SelectNextElementCommand.Execute(null);
        document.SelectNextElementCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var selectionText = document.SelectionText;
        document.DeleteSelectionCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selectionText).IsEqualTo("Doors: Single Flush 900 x 2100, ID 350211");
            await Assert.That(document.SelectedElements).IsEmpty();
            await Assert.That(document.DeleteSelectionCommand.CanExecute(null)).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(350211)).IsNull();
        }
    }

    [Test]
    public async Task Document_UndoDeletion_ReturnsElementOnce()
    {
        // Arrange
        var document = ViewModel.Document;
        var canUndoBeforeDeletion = document.UndoCommand.CanExecute(null);
        document.SelectNextElementCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var elementId = document.SelectedElements.Single().Id;
        document.DeleteSelectionCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var canUndoAfterDeletion = document.UndoCommand.CanExecute(null);

        // Act
        document.UndoCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(canUndoBeforeDeletion).IsFalse();
            await Assert.That(canUndoAfterDeletion).IsTrue();
            await Assert.That(document.UndoCommand.CanExecute(null)).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(elementId)).IsNotNull();
        }
    }

    [Test]
    public async Task Document_SelectDoors_SelectsDoorsOfOneLevel()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.SelectDoorsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.SelectedElements.Count).IsGreaterThan(1);
            await Assert.That(document.SelectedElements.Select(static element => (element.Category.Name, element.Level)).Distinct()).HasSingleItem();
            await Assert.That(document.SelectionText).IsEqualTo($"Doors: {document.SelectedElements.Count} elements");
        }
    }

    [Test]
    public async Task Document_ProjectWithoutDoors_DisablesCommandsOfDoors()
    {
        // Arrange
        var document = ViewModel.Document;
        var hadDoors = document.SelectDoorsCommand.CanExecute(null) && document.RenumberDoorsCommand.CanExecute(null);

        // Act
        ViewModel.Revit.ModelSize = ModelSize.Empty;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hadDoors).IsTrue();
            await Assert.That(document.SelectDoorsCommand.CanExecute(null)).IsFalse();
            await Assert.That(document.RenumberDoorsCommand.CanExecute(null)).IsFalse();
            await Assert.That(document.SelectNextElementCommand.CanExecute(null)).IsTrue();
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(10_000)]
    public async Task Document_RaiseEvents_RaisesSelectedNumber(int eventCount, CancellationToken cancellationToken)
    {
        // Arrange
        var document = ViewModel.Document;
        var events = Session.Addin.CreateCommandContracts().Events!;
        await events.SubscribeAsync(new SubscribeRequest { Names = [.. Session.Addin.Events.ArgumentTypes.Keys] }, cancellationToken);
        var raisedCount = 0;
        events.Raised += (_, _) => raisedCount++;

        // Act
        document.EventCount = eventCount;
        document.RaiseEventsCommand.Execute(null);

        // Assert
        await Assert.That(raisedCount).IsEqualTo(eventCount);
        await Assert.That(document.EventCounts).Contains(eventCount);
    }

    [Test]
    public async Task Document_RejectedTransaction_ShowsMessageAndChangesNothing()
    {
        // Arrange
        var document = ViewModel.Document;
        ViewModel.Revit.ShouldRejectTransactions = true;

        // Act
        document.RenumberDoorsCommand.Execute(null);
        var rejectionMessage = document.RejectionMessage;
        document.CloseRejectionCommand.Execute(null);
        var hasRejectionAfterClosing = document.HasRejection;
        var descriptionAfterRejection = Session.Addin.Revit.Session.Document!.FindElement(350211)!.Mark;
        ViewModel.Revit.ShouldRejectTransactions = false;
        document.RenumberDoorsCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rejectionMessage).IsEqualTo("Can't keep elements joined.");
            await Assert.That(descriptionAfterRejection).IsEqualTo("1");
            await Assert.That(hasRejectionAfterClosing).IsFalse();
            await Assert.That(document.HasRejection).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.Document!.FindElement(350211)!.Mark).IsEqualTo("101");
        }
    }

    [Test]
    public async Task IsNewProjectOpen_ModelSizeChanges_FollowsRevit()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.IsNewProjectOpen = true;
        var openNames = Session.Addin.Revit.Session.Documents.Select(static openDocument => openDocument.Name).ToArray();
        ViewModel.Revit.ModelSize = ModelSize.Empty;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openNames).IsEquivalentTo(["Snowdon Towers Sample Architectural.rvt", "Project1"], CollectionOrdering.Matching);
            await Assert.That(Session.Addin.Revit.Session.Documents).HasSingleItem();
            await Assert.That(document.IsNewProjectOpen).IsFalse();
        }
    }

    [Test]
    public async Task IsNewProjectActive_ProjectCloses_ActivatesDocument()
    {
        // Arrange
        var document = ViewModel.Document;
        document.IsNewProjectOpen = true;

        // Act
        document.IsNewProjectActive = true;
        var activeName = Session.Addin.Revit.Session.ActiveDocument?.Name;
        document.IsNewProjectOpen = false;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(activeName).IsEqualTo("Project1");
            await Assert.That(document.IsNewProjectActive).IsFalse();
            await Assert.That(Session.Addin.Revit.Session.ActiveDocument?.Name).IsEqualTo("Snowdon Towers Sample Architectural.rvt");
        }
    }

    [Test]
    public async Task UnitsIndex_ImperialProject_RemainsAfterRestart()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.UnitsIndex = 1;
        document.UnitsIndex = -1;
        ViewModel.Revit.ModelSize = ModelSize.Empty;
        Dispatcher.UIThread.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.UnitsIndex).IsEqualTo(1);
            await Assert.That(Session.Addin.Revit.Session.Document!.Units).IsSameReferenceAs(ProjectUnits.Imperial);
        }
    }

    [Test]
    public async Task Document_Closed_DisablesActions()
    {
        // Arrange
        var document = ViewModel.Document;

        // Act
        document.IsDocumentOpen = false;
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(Session.Addin.Revit.IsDocumentOpen).IsFalse();
        await Assert.That(document.SelectNextElementCommand.CanExecute(null)).IsFalse();
        await Assert.That(document.RenumberDoorsCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task Document_WindowPicksFace_ShowsPickUntilDeveloperAnswers(CancellationToken cancellationToken)
    {
        // Arrange
        var document = ViewModel.Document;
        var startedPick = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Session.Addin.Selection.PickChanged += (_, _) => startedPick.TrySetResult();
        var contracts = Session.Addin.CreateCommandContracts();
        var pick = contracts.Selection!.PickAsync(new PickObjectRequest { PickKind = PickKind.Face }, cancellationToken);
        await startedPick.Task.WaitAsync(cancellationToken);

        // Act
        Dispatcher.UIThread.RunJobs();
        var pickText = document.PickText;
        var selectedTabIndex = ViewModel.SelectedTabIndex;
        document.PickCommand.Execute(null);
        var result = await pick;
        Dispatcher.UIThread.RunJobs();
        var pickedObjects = await contracts.Inspection!.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [result.ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pickText).IsEqualTo("The window is waiting for a face.");
            await Assert.That(selectedTabIndex).IsEqualTo(1);
            await Assert.That(document.IsPickActive).IsFalse();
            await Assert.That(document.PickCommand.CanExecute(null)).IsFalse();
            await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.PlanarFace");
        }
    }

    [Test]
    public async Task Commands_SelectionAndCrash_StartWindowProcess()
    {
        // Arrange
        var commands = ViewModel.Commands;
        var requests = ObserveRequests();

        // Act
        await commands.OpenSelectionCommand.ExecuteAsync(null);
        var activeView = await requests[0].Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests[0].ObjectIds }, CancellationToken.None);
        ViewModel.Document.SelectNextElementCommand.Execute(null);
        await commands.OpenSelectionCommand.ExecuteAsync(null);
        var wall = await requests[1].Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests[1].ObjectIds }, CancellationToken.None);
        var canCrash = commands.CrashWindowCommand.CanExecute(null);
        await commands.CrashWindowCommand.ExecuteAsync(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(activeView.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.ViewPlan");
            await Assert.That(wall.Objects.Single().Type).IsEqualTo("Autodesk.Revit.DB.Wall");
            await Assert.That(canCrash).IsTrue();
            await Assert.That(commands.ProcessId).IsNull();
            await Assert.That(commands.HasFailed).IsFalse();
        }
    }

    [Test]
    [Arguments(PickKind.Face, "Autodesk.Revit.DB.PlanarFace")]
    [Arguments(PickKind.LinkedElement, "Autodesk.Revit.DB.Wall")]
    public async Task Commands_Pick_OpensObjectOfSelectedKind(PickKind kind, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        var commands = ViewModel.Commands;
        var requests = ObserveRequests();

        // Act
        commands.SelectedPick = commands.Picks.Single(pick => pick.Kind == kind);
        await commands.PickCommand.ExecuteAsync(null);
        var pickedObjects = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo(expectedType);
        await Assert.That(commands.ProcessId).IsEqualTo(Session.ProcessId);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Commands_InspectSample_OpensFirstSample(bool isDocumentOpen, CancellationToken cancellationToken)
    {
        // Arrange
        Session.Addin.Revit.IsDocumentOpen = isDocumentOpen;
        var requests = ObserveRequests();

        // Act
        await ViewModel.Commands.OpenSampleCommand.ExecuteAsync(null);
        var sample = await requests.Single().Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = requests.Single().ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(sample.Objects.Single().Path).IsEqualTo("Samples[\"Sample 1\"]");
    }

    [Test]
    public async Task Commands_ThirdCrash_ShowsFailure(CancellationToken cancellationToken)
    {
        // Arrange
        var commands = ViewModel.Commands;
        var failure = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Session.Failed += (_, _) => failure.TrySetResult();

        // Act
        for (var crash = 0; crash < 3; crash++)
        {
            await commands.OpenWindowCommand.ExecuteAsync(null);
            await commands.CrashWindowCommand.ExecuteAsync(null);
        }

        await failure.Task.WaitAsync(cancellationToken);
        Dispatcher.UIThread.RunJobs();

        // Assert
        await Assert.That(commands.FailureMessage).Contains("The window process ended unexpectedly.");
    }

    /// <summary>
    ///     Records the objects that the next window process opens.
    /// </summary>
    private List<(IInspection Inspection, IReadOnlyList<string> ObjectIds)> ObserveRequests()
    {
        var requests = new List<(IInspection, IReadOnlyList<string>)>();
        Session.Addin.WindowConnected += (_, contracts) => contracts.Session.WindowRequested += (_, request) => requests.Add((contracts.Inspection!, request.ObjectIds));

        return requests;
    }

    /// <summary>
    ///     Reads the texts, the icons, and the tooltips of the buttons from the source of the ribbon.
    /// </summary>
    /// <remarks>The button that opens the window has the icon of the product, which has no name in the result.</remarks>
    private static async Task<IReadOnlyList<(string Name, string? IconName, string ToolTip)>> ReadRibbonButtonsAsync(CancellationToken cancellationToken)
    {
        await using var source = typeof(ControlPanelWindowTests).Assembly.GetManifestResourceStream("RevitRibbon.cs")!;
        var root = await CSharpSyntaxTree.ParseText(SourceText.From(source), cancellationToken: cancellationToken).GetRootAsync(cancellationToken);
        var constants = root.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(static variable => variable.Initializer is { Value: LiteralExpressionSyntax }).ToDictionary(static variable => variable.Identifier.Text, static variable => GetText(variable.Initializer!.Value));
        var create = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Single(static method => method.Identifier.Text == "Create");

        var calls = create.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Select(call => (Method: call.Expression, Arguments: call.ArgumentList.Arguments.Select(argument => constants.GetValueOrDefault($"{argument.Expression}") ?? GetText(argument.Expression)).ToArray()))
            .ToArray();

        var openName = calls.Single(static call => call.Method is MemberAccessExpressionSyntax { Name: GenericNameSyntax { Identifier.Text: "AddPushButton" } }).Arguments.Single();

        return calls
            .Select(call => call switch
            {
                { Method: GenericNameSyntax { Identifier.Text: "AddCommand" }, Arguments: [_, var name, var iconName, var toolTip] } => (name, iconName, toolTip),
                { Method: MemberAccessExpressionSyntax { Name.Identifier.Text: "SetToolTip" }, Arguments: [var toolTip] } => (openName, null, toolTip),
                _ => default((string Name, string? IconName, string ToolTip))
            })
            .Where(static button => button != default)
            .ToArray();

        static string GetText(ExpressionSyntax expression)
        {
            return expression is LiteralExpressionSyntax literal ? literal.Token.ValueText : $"{expression}";
        }
    }

    private static Bitmap ReadRibbonIcon(string iconName)
    {
        using var stream = typeof(ControlPanelWindowTests).Assembly.GetManifestResourceStream($"{iconName}{RibbonIconSize}-Light.png")!;

        return new Bitmap(stream);
    }

    /// <summary>
    ///     Draws an icon in the size of the large ribbon button.
    /// </summary>
    /// <returns>The channels of the pixels.</returns>
    private static byte[] Draw(Control icon)
    {
        var window = new Window
        {
            Width = RibbonIconSize,
            Height = RibbonIconSize,
            Background = Brushes.White,
            Foreground = Brushes.Black,
            RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = icon
        };

        window.Show();
        using var frame = window.CaptureRenderedFrame()!;
        window.Close();

        using var buffer = frame.Lock();
        var pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, startIndex: 0, pixels.Length);

        return pixels;
    }

    private async Task AssertMemberDelayAsync(int expectedMinimum, int expectedMaximum)
    {
        var expectedDelay = new MemberDelay { Minimum = TimeSpan.FromMilliseconds(expectedMinimum), Maximum = TimeSpan.FromMilliseconds(expectedMaximum) };

        using (Assert.Multiple())
        {
            await Assert.That((ViewModel.Revit.MinimumMemberDelay, ViewModel.Revit.MaximumMemberDelay)).IsEqualTo((expectedDelay.Minimum, expectedDelay.Maximum));
            await Assert.That(Session.Addin.Revit.Session.MemberDelay).IsEqualTo(expectedDelay);
        }
    }

    private static async Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        while (!condition())
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }

    private static int GetDifference(byte[] first, byte[] second)
    {
        return first.Zip(second, static (firstChannel, secondChannel) => Math.Abs(firstChannel - secondChannel)).Sum();
    }
}
