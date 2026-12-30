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

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Cli.Mcp;
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Settings.Mcp;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;
using RevitLookup.Desktop.Windows;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Settings.Mcp;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class McpPageTests
{
    [Test]
    public async Task Page_InstalledClients_ShowsClientsWithStates(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<AiClientSettings>();
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        Directory.CreateDirectory(desktop.ClientFolders.Junie);
        await File.WriteAllTextAsync(Path.Combine(desktop.ClientFolders.Cursor, "mcp.json"), """{ "mcpServers": { "revitlookup": { "command": "old" } } }""", cancellationToken);
        settings.Configure(settings.Clients.Single(static client => client.Name == "Codex"));

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Assert
        await Assert.That(ReadStates(window)).IsEquivalentTo(
        [
            ("Codex", "Configured"),
            ("Cursor", "Configured with another command. Configure it again."),
            ("Junie", "Not configured")
        ]);
        await Assert.That(window.FindVisible<Button>().Where(static button => button.Content is "Restore Defaults")).IsEmpty();
    }

    [Test]
    public async Task Page_NoClient_ShowsManualConfigurationAndTools(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Assert
        await Assert.That(window.FindVisible<SettingsGroup>().Select(static group => (string)group.Header!)).IsEquivalentTo(["Manual Configuration", "Exposed Tools"]);
    }

    [Test]
    [Arguments(WindowTheme.Light)]
    [Arguments(WindowTheme.Dark)]
    public async Task Page_Theme_HasReadableTexts(WindowTheme theme, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settings = desktop.GetService<AiClientSettings>();
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        Directory.CreateDirectory(desktop.ClientFolders.Junie);
        await File.WriteAllTextAsync(Path.Combine(desktop.ClientFolders.Cursor, "mcp.json"), "broken", cancellationToken);
        settings.Configure(settings.Clients.Single(static client => client.Name == "Codex"));
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(current => current with { Theme = theme });

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);
        var texts = TextContrast.Measure(window);

        // Assert
        await Assert.That(texts.Select(static text => text.Text)).Contains("Configured").And.Contains("Not configured").And.Contains("Changes the model");
        await Assert.That(texts.Where(static text => text.Ratio < (text.IsIcon ? 3 : 4.5))).IsEmpty();
    }

    [Test]
    public async Task Tools_Page_EqualToolsOfServer(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var serverTools = ModelServer.CreateTools(new OpenModel(new RevitConnector(static () => [], TimeProvider.System), ModelServer.Style)).Select(static tool => tool.ProtocolTool);

        // Act
        var window = await OpenPageAsync(desktop, cancellationToken);
        var pageTools = window.FindVisible<SettingsCard>().Select(static card => card.DataContext).OfType<McpTool>();

        // Assert
        await Assert.That(pageTools.Select(static tool => (tool.Name, tool.ChangesModel))).IsEquivalentTo(serverTools.Select(static tool => (tool.Name, tool.Annotations!.DestructiveHint is true)));
    }

    [Test]
    public async Task Buttons_Client_ConfigureCopyAndRemove(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        Directory.CreateDirectory(desktop.ClientFolders.Codex);
        var window = await OpenPageAsync(desktop, cancellationToken);
        var button = window.FindVisible<SplitButton>().Single();
        var menu = ((MenuFlyout)button.Flyout!).Items.OfType<MenuItem>().ToDictionary(static item => (string)item.Header!);
        button.Flyout!.ShowAt(button);
        ConnectedDesktop.Settle();
        var canRemoveBefore = menu["Remove Configuration"].IsEffectivelyEnabled;

        // Act
        button.Command!.Execute(null);
        menu["Copy Configuration"].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ConnectedDesktop.Settle();

        // Assert
        var text = await File.ReadAllTextAsync(Path.Combine(desktop.ClientFolders.Codex, "config.toml"), cancellationToken);
        await Assert.That(canRemoveBefore).IsFalse();
        await Assert.That(ReadStates(window)).IsEquivalentTo([("Codex", "Configured")]);
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo(text);

        // Act
        menu["Remove Configuration"].Command!.Execute(null);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(ReadStates(window)).IsEquivalentTo([("Codex", "Not configured")]);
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
        window.FindVisible<SplitButton>().Single().Command!.Execute(null);
        window.FindVisible<Button>().Single(static button => button.Content is "Copy Configuration").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.Settle();

        // Assert
        var format = new JsonFormat();
        var copiedEntry = format.Read((await window.Clipboard!.TryGetTextAsync())!)!;
        var writtenEntry = format.Read(await File.ReadAllTextAsync(Path.Combine(desktop.ClientFolders.Cursor, "mcp.json"), cancellationToken))!;
        await Assert.That(copiedEntry.Command).IsEqualTo(isInstalled ? launcherPath : ServerEntry.Installed.Command);
        await Assert.That(copiedEntry.IsSameServer(writtenEntry)).IsTrue();
    }

    [Test]
    public async Task AutoConfigure_BrokenFile_ShowsNextActionUntilFileIsCorrect(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var settingsPath = Path.Combine(desktop.ClientFolders.Cursor, "mcp.json");
        Directory.CreateDirectory(desktop.ClientFolders.Cursor);
        await File.WriteAllTextAsync(settingsPath, "{\n  \"mcpServers\": {\n", cancellationToken);
        var window = await OpenPageAsync(desktop, cancellationToken);

        // Act
        window.FindVisible<SplitButton>().Single().Command!.Execute(null);
        ConnectedDesktop.Settle();
        var brokenStates = ReadStates(window);
        await File.WriteAllTextAsync(settingsPath, "{}", cancellationToken);
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        window.Activate();
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(brokenStates).IsEquivalentTo([("Cursor", "The settings file has an error in line 3. Correct the file and configure the client again.")]);
        await Assert.That(ReadStates(window)).IsEquivalentTo([("Cursor", "Not configured")]);
    }

    private static async Task<MainWindow> OpenPageAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("MCP Server");

        return window;
    }

    private static (string Name, string State)[] ReadStates(MainWindow window)
    {
        return window.FindVisible<SettingsCard>()
            .Where(static card => card.DataContext is AiClientViewModel)
            .Select(static card => ((string)card.Header!, ((Grid)card.Description!).Children.OfType<TextBlock>().Single().Text!))
            .ToArray();
    }
}
