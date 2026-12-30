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

using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Tests.Settings.CommandLine;

internal sealed class TerminalProgramTests
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");

    [After(Test)]
    public void DeleteFolder()
    {
        _folder.Delete(recursive: true);
    }

    [Test]
    public async Task CompleteCommand_ProgramInPath_PreservesCommand(CancellationToken cancellationToken)
    {
        // Arrange
        var launcherPath = await InstallAsync("Launcher", cancellationToken);
        var terminalPath = await InstallAsync("Terminal", cancellationToken);
        var program = CreateProgram(launcherPath, terminalPath);

        // Act
        var command = program.CompleteCommand("revitlookup session list");

        // Assert
        await Assert.That(command).IsEqualTo("revitlookup session list");
    }

    [Test]
    [Arguments("Launcher", "{0} session list")]
    [Arguments("Program Files", "& \"{0}\" session list")]
    [Arguments("Price $5", "& \"{1}Price `$5{2}\" session list")]
    public async Task CompleteCommand_ProgramOutsidePath_StartsLauncher(string folderName, string expectedFormat, CancellationToken cancellationToken)
    {
        // Arrange
        var launcherPath = await InstallAsync(folderName, cancellationToken);
        var program = CreateProgram(launcherPath, terminalPath: "missing");

        // Act
        var command = program.CompleteCommand("revitlookup session list");

        // Assert
        await Assert.That(command).IsEqualTo(string.Format(null, expectedFormat, launcherPath, $"{_folder.FullName}{Path.DirectorySeparatorChar}", launcherPath[(_folder.FullName.Length + 1 + folderName.Length)..]));
    }

    [Test]
    public async Task CompleteCommand_MissingLauncher_StartsProgramNextToWindow()
    {
        // Arrange
        var program = new TerminalProgram(new LauncherFolders([]), new TerminalFolders(static () => []));

        // Act
        var command = program.CompleteCommand("revitlookup --help");

        // Assert
        await Assert.That(command).Contains(ServerEntry.Installed.Command!).And.EndsWith(" --help");
    }

    private static TerminalProgram CreateProgram(string launcherPath, string terminalPath)
    {
        return new TerminalProgram(new LauncherFolders([Path.GetDirectoryName(launcherPath)!]), new TerminalFolders(() => [Path.GetDirectoryName(terminalPath)]));
    }

    private async Task<string> InstallAsync(string folderName, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_folder.CreateSubdirectory(folderName).FullName, TerminalFolders.GetFileName(TerminalFolders.ProgramName));
        await File.WriteAllTextAsync(path, string.Empty, cancellationToken);

        return path;
    }
}
