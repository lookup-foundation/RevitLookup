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

using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Cli.Mcp;
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Sessions;
using RevitLookup.Desktop.Sections.Settings.Mcp;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients.Formats;
using RevitLookup.Desktop.Windows;
using RevitLookup.Ipc.Mcp;
using TUnit.Assertions.Enums;
using TUnit.Core.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sections.Settings.Mcp;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class McpPageTests
{
    [Test]
    public async Task Page_InstalledClients_ShowsStateAndNextActionOfEachClient(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<AiClientSettings>();
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        Directory.CreateDirectory(desktop.ClientFolders.Junie);
        Directory.CreateDirectory(desktop.ClientFolders.Gemini);
        await File.WriteAllTextAsync(Path.Combine(desktop.ClientFolders.Cursor, "mcp.json"), """{ "mcpServers": { "revitlookup": { "command": "old" } } }""", cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(desktop.ClientFolders.Gemini, "settings.json"), "{\n  \"mcpServers\": {\n", cancellationToken);
        settings.Configure(settings.Clients.Single(static client => client.Name == "Codex"));

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ReadStates(window)).IsEquivalentTo(
            [
                ("Codex", "Configured"),
                ("Cursor", "Outdated configuration"),
                ("Gemini CLI", "Can't read the settings file: error in line 3"),
                ("Junie", "Not configured")
            ], CollectionOrdering.Matching);

            await Assert.That(ReadActions(window, "Codex")).IsEmpty();
            await Assert.That(ReadActions(window, "Cursor")).IsEquivalentTo(["Auto-Configure"]);
            await Assert.That(ReadActions(window, "Gemini CLI")).IsEquivalentTo(["Open Settings File"]);
            await Assert.That(ReadActions(window, "Junie")).IsEquivalentTo(["Auto-Configure"]);
            await Assert.That(window.FindVisible<Button>().Where(static button => button.Content is "Restore Defaults")).IsEmpty();
            await Assert.That(window.FindVisible<SettingsExpander>().Single().IsExpanded).IsFalse();
        }
    }

    [Test]
    public async Task Page_NoClient_ShowsTextAndManualConfiguration(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Assert
        var texts = window.FindVisible<TextBlock>().Select(static text => text.Text).ToArray();
        await Assert.That(texts).Contains("No supported clients detected");
        await Assert.That(window.FindVisible<SelectableTextBlock>().Single().Text).IsEqualTo(new JsonFormat().Write(string.Empty, ServerEntry.Installed).TrimEnd());

        // Act
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        window.Activate();
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(ReadStates(window)).IsEquivalentTo([("Codex", "Not configured")]);
        await Assert.That(window.FindVisible<TextBlock>().Select(static text => text.Text)).DoesNotContain("No supported clients detected");
    }

    [Test]
    public async Task AutoConfigure_ClientWithRestart_ShowsRestartUntilPageOpensAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        Directory.CreateDirectory(desktop.ClientFolders.Kiro);
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Act
        foreach (var button in window.FindVisible<Button>().Where(static button => button.Content is "Auto-Configure").ToArray())
        {
            button.Command!.Execute(null);
        }

        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        window.Activate();
        ConnectedDesktop.RunJobs();
        var configuredStates = ReadStates(window);
        window.OpenPage("Shortcuts");
        window.OpenPage("MCP Server");

        // Assert
        await Assert.That(configuredStates).IsEquivalentTo([("Codex", "Configured. Restart the client to apply the changes."), ("Kiro", "Configured")]);
        await Assert.That(ReadStates(window)).IsEquivalentTo([("Codex", "Configured"), ("Kiro", "Configured")]);
    }

    [Test]
    public async Task Tools_Page_EqualToolsOfServer(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var serverTools = ModelServer.CreateTools(new ModelOperations(new SessionSelector(new RevitConnector(static () => [], TimeProvider.System), ModelServer.Syntax), ModelServer.Syntax)).Select(static tool => tool.ProtocolTool);

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);
        var pageTools = window.FindVisible<SettingsCard>().Select(static card => card.DataContext).OfType<McpToolViewModel>();

        // Assert
        await Assert.That(pageTools.Select(static tool => (tool.Name, tool.CanChangeModel))).IsEquivalentTo(serverTools.Select(static tool => (tool.Name, tool.Annotations!.DestructiveHint is true)));
    }

    [Test]
    public async Task Switch_Tool_ChangesOnlyItsNameInFileOfServer(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settingsPath = Path.Combine(desktop.Folders.RoamingDataPath, McpServerSettings.FileName);
        Directory.CreateDirectory(desktop.Folders.RoamingDataPath);
        await File.WriteAllTextAsync(settingsPath, """{ "disabledTools": ["run", "future"], "futureField": 1 }""", cancellationToken);
        var window = await OpenPageAsync(desktop, cancellationToken);
        var initialTools = ReadEnabledTools(window);

        // Act
        ClickSwitch(window, "set");
        ClickSwitch(window, "run");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(initialTools).IsEquivalentTo(["sessions", "find", "get", "set"]);
            await Assert.That(ReadEnabledTools(window)).IsEquivalentTo(["sessions", "find", "get", "run"]);
            await Assert.That(JsonNode.DeepEquals(JsonNode.Parse(await File.ReadAllTextAsync(settingsPath, cancellationToken)), JsonNode.Parse("""{ "disabledTools": ["future", "set"], "futureField": 1 }"""))).IsTrue();
        }
    }

    [Test]
    public async Task Switch_DamagedFile_CorrectsFile(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settingsPath = Path.Combine(desktop.Folders.RoamingDataPath, McpServerSettings.FileName);
        Directory.CreateDirectory(desktop.Folders.RoamingDataPath);
        await File.WriteAllTextAsync(settingsPath, """{ "disabledTools": [""", cancellationToken);
        var window = await OpenPageAsync(desktop, cancellationToken);
        var initialTools = ReadEnabledTools(window);

        // Act
        ClickSwitch(window, "set");

        // Assert
        await Assert.That(initialTools).IsEquivalentTo(["sessions", "find", "get"]);
        await Assert.That(ReadEnabledTools(window)).IsEquivalentTo(["sessions", "find", "get", "set"]);
        await Assert.That(McpServerSettings.Read(settingsPath).DisabledTools).IsEquivalentTo(["run"]);
    }

    [Test]
    public async Task Switch_FileThatCannotChange_ReturnsAndShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settingsPath = Path.Combine(desktop.Folders.RoamingDataPath, McpServerSettings.FileName);
        Directory.CreateDirectory(settingsPath);
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Act
        ClickSwitch(window, "find");
        var (failedTools, failureText) = (ReadEnabledTools(window), FindTool(window, "find").FailureText);
        Directory.Delete(settingsPath);
        ClickSwitch(window, "find");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(failedTools).IsEquivalentTo(["sessions", "find", "get"]);
            await Assert.That(failureText).StartsWith("Can't open the settings file");
            await Assert.That(FindTool(window, "find").FailureText).IsNull();
            await Assert.That(McpServerSettings.Read(settingsPath).DisabledTools).IsEquivalentTo(["find"]);
        }
    }

    [Test]
    [ExcludeOn(OS.Windows)]
    [UnsupportedOSPlatform("windows")]
    public async Task Switch_FileThatCannotBeRead_PreservesChoicesAndShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settingsPath = Path.Combine(desktop.Folders.RoamingDataPath, McpServerSettings.FileName);
        Directory.CreateDirectory(desktop.Folders.RoamingDataPath);
        await File.WriteAllTextAsync(settingsPath, """{ "disabledTools": ["find"] }""", cancellationToken);
        var window = await OpenPageAsync(desktop, cancellationToken);
        File.SetUnixFileMode(settingsPath, UnixFileMode.None);

        // Act
        ClickSwitch(window, "get");
        var (enabledTools, failureText) = (ReadEnabledTools(window), FindTool(window, "get").FailureText);
        File.SetUnixFileMode(settingsPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(enabledTools).IsEquivalentTo(["sessions", "get", "set", "run"]);
            await Assert.That(failureText).StartsWith("Can't open the settings file");
            await Assert.That(McpServerSettings.Read(settingsPath).DisabledTools).IsEquivalentTo(["find"]);
        }
    }

    [Test]
    public async Task Refresh_ToolTurnedOffInOtherWindow_ChangesSwitch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenPageAsync(desktop, cancellationToken);
        var initialTools = ReadEnabledTools(window);

        // Act
        await File.WriteAllTextAsync(Path.Combine(desktop.Folders.RoamingDataPath, McpServerSettings.FileName), """{ "disabledTools": ["run"] }""", cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        window.Activate();
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(initialTools).IsEquivalentTo(["sessions", "find", "get", "set", "run"]);
        await Assert.That(ReadEnabledTools(window)).IsEquivalentTo(["sessions", "find", "get", "set"]);
    }

    [Test]
    public async Task AutoConfigure_Keyboard_MovesFocusToMenuOfRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        var window = await OpenPageAsync(desktop, cancellationToken);
        window.FindVisible<Button>().Single(static button => button.Content is "Auto-Configure").Focus(NavigationMethod.Tab);

        // Act
        window.Press(PhysicalKey.Enter);
        ConnectedDesktop.RunJobs();

        // Assert
        var focusedButton = (Button)window.FocusManager.GetFocusedElement()!;
        await Assert.That(ReadActions(window, "Codex")).IsEmpty();
        await Assert.That(AutomationProperties.GetName(focusedButton)).IsEqualTo("More Actions");
        await Assert.That(focusedButton.Classes).Contains(":focus-visible");
    }

    [Test]
    public async Task Buttons_Client_ConfigureCopyAndRemove(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        var window = await OpenPageAsync(desktop, cancellationToken);
        var menuButton = window.FindVisible<Button>().Single(static button => AutomationProperties.GetName(button) is "More Actions");
        var menu = ((MenuFlyout)menuButton.Flyout!).Items.OfType<MenuItem>().ToDictionary(static item => (string)item.Header!);
        menuButton.Flyout!.ShowAt(menuButton);
        ConnectedDesktop.RunJobs();
        var canRemoveBefore = menu["Remove Configuration"].IsEffectivelyEnabled;

        // Act
        window.FindVisible<Button>().Single(static button => button.Content is "Auto-Configure").Command!.Execute(null);
        menu["Copy Stdio Config"].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ConnectedDesktop.RunJobs();

        // Assert
        var text = await File.ReadAllTextAsync(Path.Combine(desktop.ClientFolders.Codex, "config.toml"), cancellationToken);
        await Assert.That(canRemoveBefore).IsFalse();
        await Assert.That(ReadActions(window, "Codex")).IsEmpty();
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo(text);

        // Act
        menu["Remove Configuration"].Command!.Execute(null);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(ReadStates(window)).IsEquivalentTo([("Codex", "Not configured")]);
    }

    [Test]
    public async Task Menu_RowAfterOtherRow_ActsOnClientOfItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<AiClientSettings>();
        var clients = settings.Clients.Where(static client => client.Name is "Codex" or "Cursor").ToArray();
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        Array.ForEach(clients, settings.Configure);
        var texts = await Task.WhenAll(clients.Select(client => File.ReadAllTextAsync(client.SettingsPath, cancellationToken)));
        var window = await OpenPageAsync(desktop, cancellationToken);
        var openedPaths = new List<string>();

        // Act
        SelectAfterOtherRow("Copy Stdio Config");
        var copiedText = await window.Clipboard!.TryGetTextAsync();
        SelectAfterOtherRow("Open Settings File");
        SelectAfterOtherRow("Remove Configuration");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(copiedText).IsEqualTo(texts[1]);
            await Assert.That(openedPaths).IsEquivalentTo([clients[1].SettingsPath]);
            await Assert.That(ReadStates(window)).IsEquivalentTo([("Codex", "Configured"), ("Cursor", "Not configured")], CollectionOrdering.Matching);
            await Assert.That(await File.ReadAllTextAsync(clients[0].SettingsPath, cancellationToken)).IsEqualTo(texts[0]);
        }

        return;

        void SelectAfterOtherRow(string command)
        {
            Click(FindMenuButton("Codex"));
            window.Press(PhysicalKey.Escape);
            Click(FindMenuButton("Cursor"));

            var item = window.FindVisible<MenuItem>().Single(item => item.Header is string header && header == command);
            item.Click += OnItemClick;
            Click(item);
            item.Click -= OnItemClick;
        }

        void OnItemClick(object? sender, RoutedEventArgs eventArgs)
        {
            if (sender is MenuItem { Header: "Open Settings File", DataContext: AiClientViewModel client })
            {
                openedPaths.Add(client.SettingsPath);
            }
        }

        Button FindMenuButton(string clientName)
        {
            return window.FindVisible<SettingsCard>().Single(card => card.DataContext is AiClientViewModel client && client.Name == clientName).FindVisible<Button>().Single(static button => AutomationProperties.GetName(button) is "More Actions");
        }

        void Click(Control control)
        {
            window.Drag(window.GetBounds(control).Center, default);
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CopyConfiguration_OtherClient_EqualsEntryOfClients(bool isInstalled, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        var launcherPath = Path.Combine(desktop.LauncherPath, OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup");
        if (isInstalled)
        {
            Directory.CreateDirectory(desktop.LauncherPath);
            await File.WriteAllTextAsync(launcherPath, string.Empty, cancellationToken);
        }

        var window = await OpenPageAsync(desktop, cancellationToken);

        // Act
        window.FindVisible<Button>().Single(static button => button.Content is "Auto-Configure").Command!.Execute(null);
        window.FindVisible<Button>().Single(static button => AutomationProperties.GetName(button) is "Copy Stdio Config").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.RunJobs();

        // Assert
        var format = new JsonFormat();
        var copiedEntry = format.Read((await window.Clipboard!.TryGetTextAsync())!)!;
        var writtenEntry = format.Read(await File.ReadAllTextAsync(Path.Combine(desktop.ClientFolders.Cursor, "mcp.json"), cancellationToken))!;
        await Assert.That(copiedEntry.Command).IsEqualTo(isInstalled ? launcherPath : ServerEntry.Installed.Command);
        await Assert.That(copiedEntry.IsSameServer(writtenEntry)).IsTrue();
    }

    [Test]
    public async Task Refresh_CorrectedFile_ReplacesError(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settingsPath = Path.Combine(desktop.ClientFolders.Cursor, "mcp.json");
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        await File.WriteAllTextAsync(settingsPath, """{ "mcpServers": { "revitlookup": { "command": "old" } } }""", cancellationToken);
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Act
        await File.WriteAllTextAsync(settingsPath, "[]", cancellationToken);
        window.FindVisible<Button>().Single(static button => button.Content is "Auto-Configure").Command!.Execute(null);
        ConnectedDesktop.RunJobs();
        var client = (AiClientViewModel)window.FindVisible<SettingsCard>().Single(static card => card.DataContext is AiClientViewModel).DataContext!;
        var (brokenStates, brokenActions, canRemove) = (ReadStates(window), ReadActions(window, "Cursor"), client.RemoveCommand.CanExecute(null));
        var brokenText = await File.ReadAllTextAsync(settingsPath, cancellationToken);
        await File.WriteAllTextAsync(settingsPath, "{}", cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        window.Activate();
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(brokenStates).IsEquivalentTo([("Cursor", "Can't read the settings file: it must contain a JSON object")]);
            await Assert.That(brokenActions).IsEquivalentTo(["Open Settings File"]);
            await Assert.That(canRemove).IsFalse();
            await Assert.That(brokenText).IsEqualTo("[]");
            await Assert.That(ReadStates(window)).IsEquivalentTo([("Cursor", "Not configured")]);
            await Assert.That(ReadActions(window, "Cursor")).IsEquivalentTo(["Auto-Configure"]);
        }
    }

    private static async Task<LookupWindow> OpenPageAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("MCP Server");

        return window;
    }

    private static void ClickSwitch(LookupWindow window, string toolName)
    {
        window.Drag(window.GetBounds(FindSwitches(window).Single(toggle => AutomationProperties.GetName(toggle) == toolName)).Center, default);
        ConnectedDesktop.RunJobs();
    }

    private static string[] ReadEnabledTools(LookupWindow window)
    {
        return [..FindSwitches(window).Where(static toggle => toggle.IsChecked is true).Select(static toggle => AutomationProperties.GetName(toggle)!)];
    }

    private static IEnumerable<ToggleSwitch> FindSwitches(LookupWindow window)
    {
        return window.FindVisible<ToggleSwitch>().Where(static toggle => toggle.DataContext is McpToolViewModel);
    }

    private static McpToolViewModel FindTool(LookupWindow window, string toolName)
    {
        return FindSwitches(window).Select(static toggle => (McpToolViewModel)toggle.DataContext!).Single(tool => tool.Name == toolName);
    }

    private static string[] ReadActions(LookupWindow window, string clientName)
    {
        return [..window.FindVisible<SettingsCard>().Single(card => card.DataContext is AiClientViewModel client && client.Name == clientName).FindVisible<Button>().Select(static button => button.Content).OfType<string>()];
    }

    private static (string Name, string State)[] ReadStates(LookupWindow window)
    {
        return [..FindClientCards(window).Select(static card => ((string)card.Header!, ((TextBlock)card.Description!).Text!))];
    }

    private static IEnumerable<SettingsCard> FindClientCards(LookupWindow window)
    {
        return window.FindVisible<SettingsCard>().Where(static card => card.DataContext is AiClientViewModel);
    }
}
