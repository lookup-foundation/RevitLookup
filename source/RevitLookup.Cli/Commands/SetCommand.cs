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
using RevitLookup.Cli.Paths;
using RevitLookup.Cli.Sessions;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command that changes the parameters of elements.
/// </summary>
internal sealed class SetCommand : DocumentedCommand
{
    private readonly Argument<string[]> _ids = new("id") { Arity = ArgumentArity.OneOrMore, Description = "The ID of an element" };
    private readonly ModelOptions _model;
    private readonly Option<string[]> _parameters = new("--parameter") { HelpName = "name=value", Required = true, Description = "Assign a value in the units of the project. Repeat the flag to change several parameters" };

    /// <summary>
    ///     Initializes a new instance of the <see cref="SetCommand" /> class.
    /// </summary>
    /// <param name="connector">The connector to the open Revit processes.</param>
    public SetCommand(RevitConnector connector) : base("set", "Write the parameters of elements")
    {
        _model = new ModelOptions(connector);

        _parameters.Validators.Add(static result =>
        {
            foreach (var token in result.Tokens.Where(static token => token.Value.IndexOf('=') < 1))
            {
                result.AddError($"The parameter '{token.Value}' requires a name and a value, for example --parameter Mark=W-12.");
            }
        });

        Add(_ids);
        Add(_parameters);
        _model.AddTo(this);
        SetAction(RunAsync);
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Examples { get; } =
    [
        "revitlookup set 850211 850218 --parameter Mark=W-12 --parameter \"Comments=Checked\"",
        "revitlookup set 850211 --parameter Comments="
    ];

    private async Task<int> RunAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var configuration = parseResult.InvocationConfiguration;
        var assignments = parseResult.GetRequiredValue(_parameters).Select(static assignment => assignment.Split('=', count: 2));

        using var revit = await _model.ConnectAsync(parseResult, cancellationToken);
        var elements = await Task.WhenAll(parseResult.GetRequiredValue(_ids).Distinct().Select(id => revit.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = PathText.Normalize(id), DocumentId = revit.DocumentId }, cancellationToken)));

        var result = await revit.Client.Editing.WriteAsync(new WriteMembersRequest
        {
            Changes = [..elements.SelectMany(_ => assignments, static (element, assignment) => new MemberChange { ObjectId = element.ObjectId, MemberPath = PathText.CreateParameterPath(assignment[0]), Value = assignment[1] })]
        }, cancellationToken);

        var paths = elements.ToDictionary(static element => element.ObjectId, static element => element.Path);
        var rows = result.Objects.SelectMany(static element => element.Members, (element, member) => new[] { paths[element.ObjectId], member.Name, member.Value?.Text ?? "" });
        await configuration.Output.WriteAsync(TextTable.Format(["ID", "PARAMETER", "VALUE"], rows));

        foreach (var warning in result.Warnings)
        {
            await configuration.Error.WriteLineAsync($"Warning: {warning}");
        }

        return CommandLine.Success;
    }
}
