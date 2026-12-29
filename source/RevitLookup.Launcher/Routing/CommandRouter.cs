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

using RevitLookup.Launcher.Output;
using RevitLookup.Launcher.Programs;
using RevitLookup.Launcher.Sessions;
using RevitLookup.Launcher.Versions;

namespace RevitLookup.Launcher.Routing;

/// <summary>
///     Selects the version of Revit for a command and passes the command to the program of this version.
/// </summary>
/// <param name="versions">The installed versions, the latest one first.</param>
/// <param name="programs">The programs of the versions.</param>
/// <param name="terminal">The output of the launcher.</param>
/// <param name="timeProvider">The clock of the time limit.</param>
internal sealed class CommandRouter(IReadOnlyList<InstalledVersion> versions, IProgramRunner programs, ITerminal terminal, TimeProvider timeProvider)
{
    private const int Success = 0;
    private const int Failure = 1;

    /// <summary>
    ///     Runs a command.
    /// </summary>
    /// <param name="arguments">The arguments of the launcher.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the exit code of the program, or the exit code of the launcher if no program ran the command.
    /// </returns>
    /// <remarks>
    ///     The version is the first of the following:
    ///     <list type="number">
    ///         <item><description>The year or the open Revit in the option <c>--session</c>.</description></item>
    ///         <item><description>The version of the open Revit.</description></item>
    ///         <item><description>The latest installed version whose program starts.</description></item>
    ///     </list>
    /// </remarks>
    public async Task<int> RunAsync(string[] arguments)
    {
        if (versions.Count == 0)
        {
            terminal.WriteMessage("RevitLookup is not installed. Install it for your version of Revit: https://github.com/lookup-foundation/RevitLookup/releases");

            return Failure;
        }

        var request = CommandRequest.Read(arguments);
        if (request.Session is { } year && versions.FirstOrDefault(version => version.Name == year) is { } selectedVersion)
        {
            return Run([selectedVersion], arguments);
        }

        if (request.Kind is CommandKind.Other || (versions.Count == 1 && request.Session is null))
        {
            return Run(versions, arguments);
        }

        var lists = await Task.WhenAll(versions.Select(version => SessionList.ReadAsync(version, programs, timeProvider)));
        foreach (var error in lists.Select(static list => list.Error).OfType<string>())
        {
            terminal.WriteMessage(error);
        }

        var readLists = lists.Where(static list => list.Error is null).ToArray();
        if (readLists.Length == 0)
        {
            return Failure;
        }

        return request.Kind is CommandKind.SessionList ? WriteSessions([..readLists.SelectMany(static list => list.Sessions)], request.Fields) : RunInOpenVersion(readLists, request, arguments);
    }

    /// <summary>
    ///     Runs a command in the version of the open Revit, or in the latest version if Revit is closed.
    /// </summary>
    private int RunInOpenVersion(IReadOnlyList<SessionList> lists, CommandRequest request, string[] arguments)
    {
        var openVersions = lists
            .Where(list => request.Session is null ? list.Sessions.Count > 0 : list.Sessions.Any(session => session.Id == request.Session))
            .Select(static list => list.Version)
            .ToArray();

        switch (openVersions)
        {
            case [] when request.Session is not null:
                WriteSessionTable(lists);
                terminal.WriteMessage($"The session '{request.Session}' is not found. Select an open session or an installed version: {string.Join(", ", versions.Select(static version => version.Name))}.");
                return Failure;
            case []:
                return Run(lists.Select(static list => list.Version), arguments);
            case [_, _, ..] when request.Kind is CommandKind.Model:
                WriteSessionTable(lists);
                terminal.WriteMessage("Several Revit sessions are open. Select one with '--session <id>'.");
                return Failure;
            default:
                return Run([openVersions[0]], arguments);
        }
    }

    /// <summary>
    ///     Runs a command in the first program that starts.
    /// </summary>
    private int Run(IEnumerable<InstalledVersion> candidates, string[] arguments)
    {
        foreach (var version in candidates)
        {
            try
            {
                return programs.Run(version, arguments);
            }
            catch (ProgramException exception)
            {
                terminal.WriteMessage(exception.Message);
            }
        }

        return Failure;
    }

    private int WriteSessions(IReadOnlyList<OpenSession> sessions, IReadOnlyList<string>? fields)
    {
        if (fields is not null)
        {
            terminal.WriteData(SessionText.FormatJson(sessions, fields));
        }
        else if (sessions.Count > 0)
        {
            terminal.WriteData(SessionText.FormatTable(sessions));
        }

        if (sessions.Count == 0)
        {
            terminal.WriteMessage("Revit is closed. Open Revit and repeat the command.");
        }

        return Success;
    }

    private void WriteSessionTable(IEnumerable<SessionList> lists)
    {
        var sessions = lists.SelectMany(static list => list.Sessions).ToArray();
        if (sessions.Length > 0)
        {
            terminal.WriteMessage(SessionText.FormatTable(sessions));
        }
    }
}
