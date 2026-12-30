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
using Avalonia.Interactivity;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;
using CliCommandLine = RevitLookup.Cli.Commands.CommandLine;
using CliRevitConnector = RevitLookup.Cli.Sessions.RevitConnector;
using DocumentedCommand = RevitLookup.Cli.Commands.DocumentedCommand;

namespace RevitLookup.Desktop.Tests.Settings.CommandLine;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class CommandLinePageTests
{
    [Test]
    public async Task Commands_Page_EqualCommandsOfProgram()
    {
        // Arrange
        var root = CliCommandLine.CreateRootCommand(new CliRevitConnector(static () => [], TimeProvider.System), TextWriter.Null);
        var commands = root.Subcommands
            .Where(static command => !command.Hidden)
            .SelectMany(static command => command.Subcommands.Count > 0 ? command.Subcommands.Select(subcommand => (Name: $"{command.Name} {subcommand.Name}", Command: subcommand)) : [(command.Name, command)])
            .ToArray();

        // Act
        var pageCommands = new CommandLinePageViewModel(new LauncherFolders([]), new TerminalFolders(static () => [])).Commands;

        // Assert
        await Assert.That(pageCommands.Select(static command => command.Purpose)).IsEquivalentTo(commands.Select(static command => command.Command.Description!));
        foreach (var (name, command) in commands)
        {
            var text = pageCommands.Single(pageCommand => pageCommand.Purpose == command.Description).Text;
            IReadOnlyList<string> examples = command is DocumentedCommand documentedCommand ? documentedCommand.Examples : [$"revitlookup {name}"];

            await Assert.That(examples).Contains(text);
            await Assert.That(root.Parse(text["revitlookup ".Length..]).Errors).IsEmpty();
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Page_ProgramOutsidePath_CopiesItsFullPath(bool isInstalled, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var launcherPath = Path.Combine(desktop.LauncherPath, OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup");
        if (isInstalled)
        {
            Directory.CreateDirectory(desktop.LauncherPath);
            await File.WriteAllTextAsync(launcherPath, string.Empty, cancellationToken);
        }

        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.OpenPage("Command Line");
        var programPath = isInstalled ? launcherPath : ServerEntry.Installed.Command!;

        // Act
        window.FindVisible<Button>().Single(static button => button.Content is "Copy Path").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(GetAvailability(window)).IsEqualTo($"Start it by its full path: {programPath}");
        await Assert.That(await window.Clipboard!.TryGetTextAsync()).IsEqualTo(programPath);
    }

    [Test]
    public async Task IsInPath_ProgramInstalledWhilePageIsClosed_ChangesAfterRefresh()
    {
        // Arrange
        var folder = Directory.CreateTempSubdirectory("RevitLookup.Desktop.Tests");
        var page = new CommandLinePageViewModel(new LauncherFolders([]), new TerminalFolders(() => [null, string.Join(Path.PathSeparator, "missing", $"\"{folder.FullName}\"")]));
        page.Refresh();
        var availabilityBefore = page.IsInPath;

        // Act
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup"), string.Empty);
        page.Refresh();
        folder.Delete(recursive: true);

        // Assert
        await Assert.That(availabilityBefore).IsFalse();
        await Assert.That(page.IsInPath).IsTrue();
        await Assert.That(page.Availability).IsEqualTo("Works in every new terminal");
    }

    private static string GetAvailability(MainWindow window)
    {
        return (string)window.FindVisible<SettingsCard>().Single(static card => card.Header is "Command revitlookup").Description!;
    }
}
