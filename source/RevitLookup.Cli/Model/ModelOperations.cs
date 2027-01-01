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

using RevitLookup.Cli.Inspection;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Scripts;
using RevitLookup.Cli.Sessions;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Model;

/// <summary>
///     Reads and changes the model that is open in Revit.
/// </summary>
/// <param name="connector">The connector to the open Revit processes.</param>
/// <param name="syntax">The names in the messages and the form of the tables.</param>
internal sealed class ModelOperations(RevitConnector connector, CommandSyntax syntax)
{
    /// <summary>
    ///     The maximum number of results for a command without a limit, as in the <see href="https://cli.github.com/manual/gh_issue_list">GitHub CLI</see>.
    /// </summary>
    public const int DefaultLimit = 30;

    /// <summary>
    ///     Lists the open Revit processes and their documents.
    /// </summary>
    /// <param name="fields">The fields of the JSON, an empty list for the available fields, or <see langword="null" /> for a table.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the processes, or the message about a closed Revit.
    /// </returns>
    /// <exception cref="CommandException">No version returned an open Revit, and the request to at least one version failed.</exception>
    public async Task<ModelResponse> ListSessionsAsync(IReadOnlyList<string>? fields, CancellationToken cancellationToken)
    {
        if (fields is [])
        {
            return new ModelResponse($"{string.Join(Environment.NewLine, SessionFields.Names)}{Environment.NewLine}", []);
        }

        var (sessions, failures) = await GetSessionsAsync(selectedVersion: null, cancellationToken);
        var table = sessions.Count > 0 ? FormatSessions(sessions) : string.Empty;
        var text = fields is null ? table : $"{SessionFields.Format(sessions, fields)}{Environment.NewLine}";

        return new ModelResponse(text, sessions.Count > 0 ? failures : [RevitConnector.ClosedMessage]);
    }

    /// <summary>
    ///     Finds elements.
    /// </summary>
    /// <param name="query">The conditions and the form of the result.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the elements.
    /// </returns>
    /// <exception cref="CommandException">The query selects no Revit or no document, or a field is unknown.</exception>
    public async Task<ModelResponse> FindAsync(ElementQuery query, CancellationToken cancellationToken)
    {
        using var revit = await ConnectAsync(query.Selection, cancellationToken);
        var result = await revit.Client.Search.FindAsync(new FindElementsRequest
        {
            DocumentId = revit.DocumentId,
            Text = query.Text,
            Category = query.Category,
            Class = query.Class,
            Level = query.Level,
            Conditions = query.Conditions,
            Skip = 0,
            Take = query.Limit
        }, cancellationToken);

        var text = string.Empty;
        if (query.Fields is { } fields)
        {
            text = await new PathValueReader(revit.Client, query.Limit, syntax).FormatJsonAsync(result.Objects, fields, cancellationToken);
        }
        else if (result.Objects.Count > 0)
        {
            text = TextTable.Format(["ID", "NAME", "CLASS"], result.Objects.Select(static element => new[] { element.Path, element.Name, TypeName.Shorten(element.Type) }), syntax.HasAlignedColumns);
        }

        return new ModelResponse(text, [..revit.Messages, ..GetCountMessages(result.Objects.Count, result.TotalCount, "elements")]);
    }

    /// <summary>
    ///     Reads objects and values by their paths.
    /// </summary>
    /// <param name="query">The paths and the form of the result.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the objects and the values in the order of the paths.
    /// </returns>
    /// <exception cref="CommandException">The query selects no Revit or no document, the add-in can't read a member, or a field is unknown.</exception>
    public async Task<ModelResponse> GetAsync(ObjectQuery query, CancellationToken cancellationToken)
    {
        using var revit = await ConnectAsync(query.Selection, cancellationToken);
        var documentId = revit.DocumentId;
        var reader = new PathValueReader(revit.Client, query.Limit, syntax);
        var values = await Task.WhenAll(query.Paths.Select(path => reader.ReadPathAsync(InspectionPath.Normalize(path), documentId, cancellationToken)));
        var messages = values.SelectMany(value => value.Value is CollectionValue { ItemCount: var itemCount } ? GetCountMessages(Math.Min(itemCount, query.Limit), itemCount, "items").Select(message => $"{value.Path}: {message}") : []);

        if (query.Fields is { } fields)
        {
            var objects = await Task.WhenAll(values.Select(value => reader.GetObjectsAsync(value, documentId, cancellationToken)));

            return new ModelResponse(await reader.FormatJsonAsync([..objects.SelectMany(static items => items)], fields, cancellationToken), [..revit.Messages, ..messages]);
        }

        var texts = await Task.WhenAll(values.Select(value => reader.FormatTextAsync(value, cancellationToken)));

        return new ModelResponse(string.Concat(texts), [..revit.Messages, ..messages]);
    }

    /// <summary>
    ///     Writes the parameters of elements in one transaction.
    /// </summary>
    /// <param name="assignment">The elements and the values.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous write operation.
    ///     The task result contains the values after the transaction and the warnings of Revit.
    /// </returns>
    /// <exception cref="CommandException">The assignment selects no Revit or no document.</exception>
    public async Task<ModelResponse> SetAsync(ParameterAssignment assignment, CancellationToken cancellationToken)
    {
        using var revit = await ConnectAsync(assignment.Selection, cancellationToken);
        var (client, documentId) = (revit.Client, revit.DocumentId);
        var elements = await Task.WhenAll(assignment.ElementIds.Distinct().Select(id => client.Inspection.OpenAsync(new OpenObjectRequest { Path = InspectionPath.Normalize(id), DocumentId = documentId }, cancellationToken)));

        var result = await client.Editing.WriteAsync(new WriteMembersRequest
        {
            Changes = [..elements.SelectMany(_ => assignment.Values, static (element, value) => new MemberChange { ObjectId = element.ObjectId, MemberPath = InspectionPath.CreateParameterPath(value.Key), Value = value.Value })],
            MaxItemCount = 0,
            MaxTextLength = MemberText.MaxCellLength
        }, cancellationToken);

        var paths = elements.ToDictionary(static element => element.ObjectId, static element => element.Path);
        var rows = result.Objects.SelectMany(static element => element.Members, (element, member) => new[] { paths[element.ObjectId], member.Name, MemberText.GetCell(member) });

        return new ModelResponse(TextTable.Format(["ID", "PARAMETER", "VALUE"], rows, syntax.HasAlignedColumns), [..revit.Messages, ..result.Warnings.Select(static warning => $"Warning: {warning}")]);
    }

    /// <summary>
    ///     Compiles a script, runs it in Revit, and writes its output during the run.
    /// </summary>
    /// <param name="call">The script and its arguments.</param>
    /// <param name="output">The writer of the standard output and the printed objects.</param>
    /// <param name="error">The writer of the standard error, the messages of Revit, and the messages about the printed objects.</param>
    /// <param name="progress">The writer of the line about the compilation.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the script.</param>
    /// <returns>
    ///     A task that represents the asynchronous run.
    ///     The task result contains the exit code of the script.
    /// </returns>
    /// <exception cref="CommandException">The file doesn't exist or isn't a C# file, the call selects no Revit or no document, Revit can't run scripts, or the script has compilation errors.</exception>
    public async Task<ScriptResult> RunAsync(ScriptCall call, TextWriter output, TextWriter error, TextWriter progress, CancellationToken cancellationToken)
    {
        var script = new FileInfo(call.Path);
        if (!script.Exists)
        {
            throw new CommandException($"The script '{call.Path}' is not found. Write the path of a C# file.");
        }

        if (!script.Extension.Equals(".cs", StringComparison.OrdinalIgnoreCase))
        {
            throw new CommandException($"The script '{call.Path}' requires the extension '.cs'.");
        }

        using var revit = await ConnectAsync(call.Selection, cancellationToken);
        if (!revit.Session.Capabilities.Contains(RevitCapability.Scripts))
        {
            throw new CommandException($"A script requires Revit 2025 or later. The session is Revit {revit.Session.RevitVersion}.");
        }

        var references = await revit.Client.Scripts.GetReferencesAsync(cancellationToken);
        await progress.WriteLineAsync($"Compiling {script.Name}…");
        using var build = await ScriptBuild.CreateAsync(script, references, cancellationToken);
        var runner = new ScriptRunner(revit.Client.Scripts, syntax, output, error);

        var result = await runner.RunAsync(new RunScriptRequest
        {
            AssemblyPath = build.AssemblyPath,
            Arguments = call.Arguments,
            DocumentId = revit.DocumentId,
            ShouldCommit = call.ShouldCommit,
            MaxItemCount = DefaultLimit,
            MaxTextLength = MemberText.MaxCellLength
        }, cancellationToken);

        return result with { Messages = [..revit.Messages, ..result.Messages] };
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

    private async Task<ConnectedRevit> ConnectAsync(ModelSelection selection, CancellationToken cancellationToken)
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

    private string FormatSessions(IEnumerable<OpenSession> sessions)
    {
        var rows = sessions.Select(static session => new[] { $"{session.ProcessId}", session.RevitVersion, FormatDocuments(session.Documents) });

        return TextTable.Format(["ID", "REVIT", "DOCUMENTS"], rows, syntax.HasAlignedColumns);
    }

    private static string FormatDocuments(IReadOnlyList<OpenDocument> documents)
    {
        return string.Join(", ", documents.Select(static document => document.IsActive ? $"{document.Name} (active)" : document.Name));
    }

    private async Task<(IReadOnlyList<OpenSession> Sessions, IReadOnlyList<string> Failures)> GetSessionsAsync(string? selectedVersion, CancellationToken cancellationToken)
    {
        var versions = await connector.GetSessionsAsync(selectedVersion, cancellationToken);
        var sessions = versions.SelectMany(static version => version.Sessions).ToArray();
        var failures = versions
            .Where(static version => version.Failure is not null)
            .Select(version => $"Revit {version.RevitVersion}: {ErrorMessage.Create(version.Failure!, syntax)}")
            .ToArray();

        return sessions.Length == 0 && failures.Length > 0 ? throw new CommandException(string.Join(Environment.NewLine, failures)) : (sessions, failures);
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

    private IEnumerable<string> GetCountMessages(int count, int totalCount, string results)
    {
        if (totalCount == 0)
        {
            yield return $"0 {results} found.";
        }
        else if (count < totalCount)
        {
            yield return $"Showing {count:N0} of {totalCount:N0} {results}. Set {syntax.Limit} to see more.";
        }
    }
}
