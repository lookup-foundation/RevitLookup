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

using System.CommandLine;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Sessions;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the options that select the Revit and the document of a command.
/// </summary>
/// <param name="connector">The connector to the open Revit processes.</param>
internal sealed class ModelOptions(RevitConnector connector)
{
    private readonly Option<string?> _document = CreateDocumentOption();
    private readonly Option<string?> _session = CreateSessionOption();

    /// <summary>
    ///     Creates the option for the session.
    /// </summary>
    /// <returns>The option.</returns>
    public static Option<string?> CreateSessionOption()
    {
        return new Option<string?>("--session", "-s") { HelpName = "id", Description = "Use this Revit session, such as 2027" };
    }

    /// <summary>
    ///     Creates the option for the document.
    /// </summary>
    /// <returns>The option.</returns>
    public static Option<string?> CreateDocumentOption()
    {
        return new Option<string?>("--document", "-d") { HelpName = "title", Description = "Use this open document instead of the active one" };
    }

    /// <summary>
    ///     Formats the open Revit processes.
    /// </summary>
    /// <param name="sessions">The open Revit processes.</param>
    /// <returns>The table.</returns>
    public static string FormatSessions(IEnumerable<OpenSession> sessions)
    {
        return TextTable.Format(["ID", "REVIT", "DOCUMENTS"], sessions.Select(static session => new[] { $"{session.ProcessId}", session.RevitVersion, string.Join(", ", session.Documents.Select(static document => document.Name)) }));
    }

    /// <summary>
    ///     Adds the options to a command.
    /// </summary>
    /// <param name="command">The command.</param>
    public void AddTo(Command command)
    {
        command.Add(_session);
        command.Add(_document);
    }

    /// <summary>
    ///     Connects to the selected Revit and finds the selected document.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the connection.
    /// </returns>
    /// <exception cref="CommandException">The options select no Revit or no document.</exception>
    public async Task<ConnectedRevit> ConnectAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var client = await connector.ConnectAsync(sessions => SelectSession(sessions, parseResult.GetValue(_session)), cancellationToken);

        try
        {
            var state = await client.InitializeAsync(cancellationToken);

            return new ConnectedRevit(client, SelectDocument(state.Documents, parseResult.GetValue(_document))?.Id);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private static OpenSession SelectSession(IReadOnlyList<OpenSession> sessions, string? id)
    {
        if (id is null)
        {
            return sessions is [var onlySession] ? onlySession : throw new CommandException($"{FormatSessions(sessions)}{Environment.NewLine}Several Revit sessions are open. Select one with '--session <id>'.");
        }

        if (sessions.FirstOrDefault(session => $"{session.ProcessId}" == id) is { } session)
        {
            return session;
        }

        // The version is unique if one Revit is open
        return sessions.Where(openSession => openSession.RevitVersion == id).ToArray() switch
        {
            [var onlySession] => onlySession,
            [] => throw new CommandException($"{FormatSessions(sessions)}{Environment.NewLine}The session '{id}' is closed. Select an open one with '--session <id>'."),
            _ => throw new CommandException($"{FormatSessions(sessions)}{Environment.NewLine}Several sessions of Revit {id} are open. Select one with '--session <id>'.")
        };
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
}
