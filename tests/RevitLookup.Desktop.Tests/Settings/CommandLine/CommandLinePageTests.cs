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
using Avalonia.Input.Platform;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Tests.Inspector;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;
using CliCommandLine = RevitLookup.Cli.Commands.CommandLine;
using CliRevitConnector = RevitLookup.Cli.Sessions.RevitConnector;

namespace RevitLookup.Desktop.Tests.Settings.CommandLine;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class CommandLinePageTests
{
    [Test]
    public async Task Commands_Page_AreValidForProgram()
    {
        // Arrange
        var root = CliCommandLine.CreateRootCommand(new CliRevitConnector(static () => [], TimeProvider.System), TextWriter.Null);
        var page = CreatePage(new TerminalFolders(static () => []));

        // Assert
        using (Assert.Multiple())
        {
            foreach (var command in page.Commands.Concat(page.HelpCommands))
            {
                await Assert.That(command.Text).StartsWith("revitlookup ");
                await Assert.That(root.Parse(command.Text["revitlookup ".Length..]).Errors).IsEmpty();
            }
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Card_Click_CopiesCommandForTerminal(bool isInPath, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        if (isInPath)
        {
            desktop.AddTerminalProgram();
        }

        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Command Line");

        // Act
        window.Click(window.FindVisible<SettingsCard>().Single(static card => card.Header is "List open models"));
        ConnectedDesktop.Settle();

        // Assert
        var program = isInPath ? "revitlookup" : ServerEntry.Installed.Command;
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo($"{program} session list");
    }

    [Test]
    public async Task Card_Click_ShowsCheckMarkOnlyInItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Command Line");
        var cards = window.FindVisible<SettingsCard>().Where(static card => card.IsClickEnabled).ToArray();

        // Act
        window.Click(cards[1]);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(cards.Select(static card => card.FindVisible<SymbolIcon>().Last().Symbol)).IsEquivalentTo([Symbol.Copy, Symbol.Checkmark, Symbol.Copy, Symbol.Copy, Symbol.Copy, Symbol.Copy], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(true, new[] { "Available in the terminal as revitlookup" })]
    [Arguments(false, new[] { "The revitlookup command is not in PATH", "Copied commands contain the full path to the program" })]
    public async Task Page_StateOfProgram_IsVisible(bool isInPath, string[] expectedTexts, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        if (isInPath)
        {
            desktop.AddTerminalProgram();
        }

        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.OpenPage("Command Line");

        // Assert
        var card = window.FindVisible<SettingsCard>().Single(static card => card.Header is "RevitLookup CLI");
        await Assert.That(card.FindVisible<TextBlock>().Select(static text => text.Text!).Where(static text => text.Contains(' '))).IsEquivalentTo(["RevitLookup CLI", "Explore and change the open Revit model from the terminal", ..expectedTexts, "Open Terminal"]);
    }

    [Test]
    [Arguments(800)]
    [Arguments(1400)]
    public async Task Cards_EachWidth_HaveCopyIconsInOneColumn(double width, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width, 1000);

        // Act
        window.OpenPage("Command Line");

        // Assert
        var edges = window.FindVisible<SettingsCard>().Where(static card => card.IsClickEnabled).Select(card => window.GetPlace(card.FindVisible<SymbolIcon>().Last()).Right).ToArray();
        await Assert.That(edges).Count().IsEqualTo(6);
        await Assert.That(edges.Distinct()).HasSingleItem();
    }

    [Test]
    public async Task IsInPath_ProgramInstalledWhilePageIsClosed_ChangesAfterRefresh()
    {
        // Arrange
        var folder = Directory.CreateTempSubdirectory("RevitLookup.Desktop.Tests");
        var page = CreatePage(new TerminalFolders(() => [null, string.Join(Path.PathSeparator, "missing", $"\"{folder.FullName}\"")]));
        page.Refresh();
        var availabilityBefore = page.IsInPath;

        // Act
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup"), string.Empty);
        page.Refresh();
        folder.Delete(recursive: true);

        // Assert
        await Assert.That(availabilityBefore).IsFalse();
        await Assert.That(page.IsInPath).IsTrue();
    }

    private static CommandLinePageViewModel CreatePage(TerminalFolders folders)
    {
        return new CommandLinePageViewModel(new TerminalProgram(new LauncherFolders([]), folders), new Terminal(folders, static _ => { }, NullLogger<Terminal>.Instance), TimeProvider.System);
    }
}
