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

using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Sections.Settings.CommandLine;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.CommandLine;

internal sealed class TerminalTests
{
    private readonly List<ProcessStartInfo> _startedPrograms = [];

    [Test]
    [Arguments(null, "wt.exe")]
    [Arguments("wt.exe", "powershell.exe")]
    public async Task Open_Computer_StartsWindowsTerminalOrPowerShell(string? missingProgram, string expectedProgram)
    {
        // Arrange
        var terminal = CreateTerminal(missingProgram);

        // Act
        terminal.Open();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_startedPrograms.Select(static program => program.FileName)).IsEquivalentTo([expectedProgram], CollectionOrdering.Matching);
            await Assert.That(_startedPrograms[0].Environment["PATH"]).IsEqualTo($"Computer{Path.PathSeparator}User");
            await Assert.That(_startedPrograms[0].WorkingDirectory).IsEqualTo(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        }
    }

    [Test]
    public async Task OpenTerminalCommand_RejectedStart_ShowsReasonUntilNextSuccess()
    {
        // Arrange
        const int accessDenied = 5;

        var isRejected = true;
        var terminal = new Terminal(new TerminalFolders(static () => []), _ =>
        {
            if (isRejected)
            {
                throw new Win32Exception(accessDenied, "The start of the program failed");
            }
        }, NullLogger<Terminal>.Instance);

        var page = new CommandLinePageViewModel(new TerminalProgram(new LauncherFolders([]), new TerminalFolders(static () => [])), terminal, TimeProvider.System);

        // Act
        page.OpenTerminalCommand.Execute(null);
        var failureText = page.FailureText;
        isRejected = false;
        page.OpenTerminalCommand.Execute(null);

        // Assert
        await Assert.That(failureText).IsEqualTo($"Can't open the terminal: {new Win32Exception(accessDenied).Message}");
        await Assert.That(page.FailureText).IsNull();
    }

    // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
    private Terminal CreateTerminal(string? missingProgram)
    {
        return new Terminal(new TerminalFolders(static () => ["Computer", null, "User"]), program =>
        {
            if (program.FileName == missingProgram)
            {
                throw new Win32Exception();
            }

            _startedPrograms.Add(program);
        }, NullLogger<Terminal>.Instance);
    }
}
