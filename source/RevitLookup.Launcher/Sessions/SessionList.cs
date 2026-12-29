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

using System.Text.Json;
using RevitLookup.Launcher.Programs;
using RevitLookup.Launcher.Versions;

namespace RevitLookup.Launcher.Sessions;

/// <summary>
///     Represents the open Revit processes of one installed version.
/// </summary>
/// <param name="Version">The installed version.</param>
/// <param name="Sessions">The open Revit processes, or an empty list if the program returned no list.</param>
/// <param name="Error">The problem of the program, or <see langword="null" /> if it returned the list.</param>
internal sealed record SessionList(InstalledVersion Version, IReadOnlyList<OpenSession> Sessions, string? Error)
{
    /// <summary>
    ///     The time in which a program returns its list. The command line waits the same time for a Revit.
    /// </summary>
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    ///     Reads the open Revit processes of a version from its program.
    /// </summary>
    /// <param name="version">The installed version.</param>
    /// <param name="programs">The programs of the versions.</param>
    /// <param name="timeProvider">The clock of the time limit.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the list, or the problem of the program.
    /// </returns>
    public static async Task<SessionList> ReadAsync(InstalledVersion version, IProgramRunner programs, TimeProvider timeProvider)
    {
        using var timeout = new CancellationTokenSource(ResponseTimeout, timeProvider);

        try
        {
            var text = await programs.ReadAsync(version, ["session", "list", "--json", string.Join(',', OpenSession.FieldNames)], timeout.Token);
            using var document = JsonDocument.Parse(text);

            return new SessionList(version, [..document.RootElement.EnumerateArray().Select(session => new OpenSession(version, session.Clone()))], Error: null);
        }
        catch (ProgramException exception)
        {
            return new SessionList(version, [], exception.Message);
        }
        catch (JsonException)
        {
            return new SessionList(version, [], ProgramException.CreateDamaged(version, "returned no list of sessions").Message);
        }
        catch (OperationCanceledException)
        {
            return new SessionList(version, [], $"The program of RevitLookup for Revit {version.Name} took more than {ResponseTimeout.TotalSeconds} seconds to respond. Restart Revit {version.Name}.");
        }
    }
}
