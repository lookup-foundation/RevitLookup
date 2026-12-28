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

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command that lists the open Revit processes.
/// </summary>
internal sealed class SessionListCommand : DocumentedCommand
{
    private static readonly Dictionary<string, Func<OpenSession, string>> Fields = new()
    {
        ["id"] = static session => $"{session.ProcessId}",
        ["revitVersion"] = static session => JsonText.FormatText(session.RevitVersion),
        ["documents"] = static session => JsonText.FormatList(session.Documents.Select(static document => document.Name))
    };

    private readonly RevitConnector _connector;
    private readonly JsonOption _json = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="SessionListCommand" /> class.
    /// </summary>
    /// <param name="connector">The connector to the open Revit processes.</param>
    public SessionListCommand(RevitConnector connector) : base("list", "List the open Revit sessions and their documents")
    {
        _connector = connector;

        _json.Validators.Add(result =>
        {
            foreach (var field in JsonOption.GetFields(result).Where(static field => !Fields.ContainsKey(field)))
            {
                result.AddError($"The field '{field}' is unknown. The fields are: {string.Join(", ", Fields.Keys)}.");
            }
        });

        Add(_json);
        SetAction(RunAsync);
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Examples { get; } =
    [
        "revitlookup session list",
        "revitlookup session list --json id,documents"
    ];

    private async Task<int> RunAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var configuration = parseResult.InvocationConfiguration;
        var fields = _json.GetFields(parseResult);

        if (fields is [])
        {
            await configuration.Output.WriteLineAsync(string.Join(Environment.NewLine, Fields.Keys));

            return CommandLine.Success;
        }

        var sessions = await _connector.GetSessionsAsync(cancellationToken);

        if (fields is not null)
        {
            await configuration.Output.WriteLineAsync(JsonText.FormatDocument([..sessions.Select(session => JsonText.FormatObject(fields.Select(field => (field, Fields[field](session)))))]));
        }
        else if (sessions.Count > 0)
        {
            await configuration.Output.WriteAsync(ModelOptions.FormatSessions(sessions));
        }

        if (sessions.Count == 0)
        {
            await configuration.Error.WriteLineAsync(_connector.ClosedMessage);
        }

        return CommandLine.Success;
    }
}
