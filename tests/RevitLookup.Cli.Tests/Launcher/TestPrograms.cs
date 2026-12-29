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

/// <summary>
///     Represents the programs of installed versions that return a prepared list of sessions.
/// </summary>
internal sealed class TestPrograms : IProgramRunner
{
    private readonly HashSet<string> _damagedVersions = [];
    private readonly Dictionary<string, Func<CancellationToken, Task<string>>> _sessions = [];

    /// <summary>
    ///     Gets the versions that received a command, with the arguments of the command.
    /// </summary>
    public List<string> Commands { get; } = [];

    /// <summary>
    ///     Gets the versions whose sessions the launcher requested.
    /// </summary>
    public List<string> SessionRequests { get; } = [];

    /// <summary>
    ///     Gets the installed versions, the latest one first.
    /// </summary>
    public IReadOnlyList<InstalledVersion> Versions => InstalledVersions.Order(_sessions.Keys.Select(static year => new InstalledVersion(year, $"{year}.exe")));

    /// <summary>
    ///     Installs a version.
    /// </summary>
    /// <param name="year">The year of Revit.</param>
    /// <param name="processIds">The identifiers of the open Revit processes.</param>
    /// <returns>The programs for chaining.</returns>
    public TestPrograms Install(string year, params int[] processIds)
    {
        var sessions = processIds.Select(processId => $$"""{ "id": {{processId}}, "revitVersion": "{{year}}", "documents": ["Tower {{processId}}.rvt"] }""");

        return Install(year, _ => Task.FromResult($"[{string.Join(", ", sessions)}]"));
    }

    /// <summary>
    ///     Installs a version whose program doesn't start.
    /// </summary>
    /// <param name="year">The year of Revit.</param>
    /// <returns>The programs for chaining.</returns>
    public TestPrograms InstallDamaged(string year)
    {
        _damagedVersions.Add(year);

        return Install(year);
    }

    /// <summary>
    ///     Installs a version.
    /// </summary>
    /// <param name="year">The year of Revit.</param>
    /// <param name="readSessions">The function that returns the output of the command <c>session list</c>.</param>
    /// <returns>The programs for chaining.</returns>
    public TestPrograms Install(string year, Func<CancellationToken, Task<string>> readSessions)
    {
        _sessions.Add(year, readSessions);

        return this;
    }

    /// <inheritdoc />
    /// <returns>The year of the version.</returns>
    public int Run(InstalledVersion version, IReadOnlyList<string> arguments)
    {
        ThrowIfDamaged(version);
        Commands.Add($"{version.Name}: {string.Join(' ', arguments)}");

        return int.Parse(version.Name);
    }

    /// <inheritdoc />
    public Task<string> ReadAsync(InstalledVersion version, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ThrowIfDamaged(version);
        SessionRequests.Add($"{version.Name}: {string.Join(' ', arguments)}");

        return _sessions[version.Name](cancellationToken);
    }

    private void ThrowIfDamaged(InstalledVersion version)
    {
        if (_damagedVersions.Contains(version.Name))
        {
            throw ProgramException.CreateDamaged(version, "failed to start");
        }
    }
}
