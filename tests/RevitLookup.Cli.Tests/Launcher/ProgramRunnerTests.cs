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

using RevitLookup.Launcher.Programs;
using RevitLookup.Launcher.Versions;

namespace RevitLookup.Cli.Tests.Launcher;

internal sealed class ProgramRunnerTests
{
    private readonly ProgramRunner _programs = new();

    [Test]
    [MethodDataSource(nameof(GetDamagedPaths))]
    public async Task Run_DamagedProgram_NamesVersionAndNextStep(string path)
    {
        // Arrange
        var version = new InstalledVersion("2027", path);

        // Act
        var exception = Assert.Throws<ProgramException>(() => _programs.Run(version, ["find"]));

        // Assert
        await AssertDamagedAsync(exception, path);
    }

    [Test]
    [MethodDataSource(nameof(GetDamagedPaths))]
    public async Task Read_DamagedProgram_NamesVersionAndNextStep(string path, CancellationToken cancellationToken)
    {
        // Arrange
        var version = new InstalledVersion("2027", path);

        // Act
        var exception = await Assert.ThrowsAsync<ProgramException>(() => _programs.ReadAsync(version, ["session", "list"], cancellationToken));

        // Assert
        await AssertDamagedAsync(exception!, path);
    }

    /// <summary>
    ///     Returns the registered paths of damaged versions.
    /// </summary>
    /// <returns>An empty value, a relative path, a deleted file, a folder, and a file that isn't a program.</returns>
    public static IEnumerable<string> GetDamagedPaths()
    {
        return ["", "RevitLookup.Cli", Path.Combine(AppContext.BaseDirectory, "Deleted", "RevitLookup.Cli"), AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, "RevitLookup.Cli.Tests.deps.json")];
    }

    private static async Task AssertDamagedAsync(ProgramException exception, string path)
    {
        using (Assert.Multiple())
        {
            await Assert.That(exception.Message).StartsWith("The program of RevitLookup for Revit 2027 ");
            await Assert.That(exception.Message).EndsWith($"('{path}'). Repair or uninstall it in the installed apps of Windows.");
        }
    }
}
