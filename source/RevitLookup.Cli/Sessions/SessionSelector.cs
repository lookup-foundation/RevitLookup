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

using RevitLookup.Cli.Output;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Selects the Revit and the document of a command.
/// </summary>
/// <param name="connector">The connector to the open Revit processes.</param>
/// <param name="syntax">The names in the messages and the form of the table.</param>
internal sealed class SessionSelector(RevitConnector connector, CommandSyntax syntax)
{
    /// <summary>
    ///     Connects to the selected Revit.
    /// </summary>
    /// <param name="selection">The Revit and the document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the connection and the selected document.
    /// </returns>
    /// <exception cref="CommandException">Revit is closed or doesn't respond, or the selection matches several sessions, no session, or no document.</exception>
    public async Task<ConnectedRevit> ConnectAsync(ModelSelection selection, CancellationToken cancellationToken)
    {
        var (sessions, failures) = await GetSessionsAsync(selection.Session, cancellationToken);
        if (sessions.Count == 0)
        {
            throw new CommandException(RevitConnector.ClosedMessage);
        }

        var client = await connector.ConnectAsync(SelectSession(sessions, failures, selection.Session), cancellationToken);

        try
        {
            var state = await client.InitializeAsync(cancellationToken);

            return new ConnectedRevit(client, state, SelectDocument(state.Documents, selection.Document)?.Id, failures);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>
    ///     Reads the open Revit processes of all versions.
    /// </summary>
    /// <param name="selectedVersion">The year to which the request is limited, if this version has an open Revit. Another text has no effect.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the processes and the messages about the versions of Revit that returned no list.
    /// </returns>
    /// <exception cref="CommandException">No version returned an open Revit, and the request to at least one version failed.</exception>
    public async Task<(IReadOnlyList<OpenSession> Sessions, IReadOnlyList<string> Failures)> GetSessionsAsync(string? selectedVersion, CancellationToken cancellationToken)
    {
        var versions = await connector.GetSessionsAsync(selectedVersion, cancellationToken);
        var sessions = versions.SelectMany(static version => version.Sessions).ToArray();
        var failures = versions
            .Where(static version => version.Failure is not null)
            .Select(version => $"Revit {version.RevitVersion}: {ErrorMessage.Create(version.Failure!, syntax)}")
            .ToArray();

        return sessions.Length == 0 && failures.Length > 0 ? throw new CommandException(string.Join(Environment.NewLine, failures)) : (sessions, failures);
    }

    /// <summary>
    ///     Formats the open Revit processes as a table.
    /// </summary>
    /// <param name="sessions">The open Revit processes.</param>
    /// <returns>The identifier, the version, and the documents of one process in each line.</returns>
    public string FormatSessions(IEnumerable<OpenSession> sessions)
    {
        var rows = sessions.Select(static session => new[] { $"{session.ProcessId}", session.RevitVersion, FormatDocuments(session.Documents) });

        return TextTable.Format(["ID", "REVIT", "DOCUMENTS"], rows, syntax.HasAlignedColumns);
    }

    private static string FormatDocuments(IReadOnlyList<OpenDocument> documents)
    {
        return string.Join(", ", documents.Select(static document => document.IsActive ? $"{document.Name} (active)" : document.Name));
    }

    private static OpenDocument? SelectDocument(IReadOnlyList<OpenDocument> documents, string? title)
    {
        if (title is null)
        {
            return null;
        }

        return documents.FirstOrDefault(document => document.Name.Equals(title, StringComparison.OrdinalIgnoreCase))
               ?? documents.FirstOrDefault(document => Path.GetFileNameWithoutExtension(document.Name).Equals(title, StringComparison.OrdinalIgnoreCase))
               ?? throw new CommandException($"The document '{title}' is closed. Open it in Revit, or select an open one: {string.Join(", ", documents.Select(static document => $"'{document.Name}'"))}.");
    }

    private OpenSession SelectSession(IReadOnlyList<OpenSession> sessions, IReadOnlyList<string> failures, string? id)
    {
        if (id is null)
        {
            return sessions is [var onlySession] ? onlySession : throw CreateException($"Several Revit sessions are open. Select one with {syntax.Session}.");
        }

        if (sessions.FirstOrDefault(session => $"{session.ProcessId}" == id) is { } selectedSession)
        {
            return selectedSession;
        }

        return sessions.Where(openSession => openSession.RevitVersion == id).ToArray() switch
        {
            [var onlySession] => onlySession,
            [] => throw CreateException($"The session '{id}' is closed. Select an open one with {syntax.Session}."),
            _ => throw CreateException($"Several sessions of Revit {id} are open. Select one with {syntax.Session}.")
        };

        CommandException CreateException(string message)
        {
            return new CommandException(string.Join(Environment.NewLine, [FormatSessions(sessions), ..failures, message]));
        }
    }
}
