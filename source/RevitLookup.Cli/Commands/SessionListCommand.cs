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
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command that lists the open Revit processes.
/// </summary>
internal sealed class SessionListCommand : DocumentedCommand
{
    private readonly JsonOption _json = new();
    private readonly ModelOperations _model;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SessionListCommand" /> class.
    /// </summary>
    /// <param name="model">The open model.</param>
    public SessionListCommand(ModelOperations model) : base("list", "List the open Revit sessions and their documents")
    {
        _model = model;

        _json.Validators.Add(static result =>
        {
            foreach (var field in JsonOption.GetFields(result).Where(static field => !SessionFields.Names.Contains(field)))
            {
                result.AddError($"The field '{field}' is unknown. The fields are: {string.Join(", ", SessionFields.Names)}.");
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
        var response = await _model.ListSessionsAsync(_json.GetFields(parseResult), cancellationToken);

        return await CommandLine.WriteAsync(parseResult.InvocationConfiguration, response);
    }
}
