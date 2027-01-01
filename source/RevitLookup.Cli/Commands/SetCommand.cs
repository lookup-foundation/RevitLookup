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

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command that changes the parameters of elements.
/// </summary>
internal sealed class SetCommand : DocumentedCommand
{
    private readonly Argument<string[]> _ids = new("id") { Arity = ArgumentArity.OneOrMore, Description = "The ID of an element" };
    private readonly ModelOperations _model;
    private readonly Option<string[]> _parameters = new("--parameter") { HelpName = "name=value", Required = true, Description = "Assign a value in the units of the project. Repeat the flag to change several parameters" };
    private readonly ModelOptions _selection = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="SetCommand" /> class.
    /// </summary>
    /// <param name="model">The open model.</param>
    public SetCommand(ModelOperations model) : base("set", "Change parameters of elements")
    {
        _model = model;

        _parameters.Validators.Add(static result =>
        {
            foreach (var token in result.Tokens.Where(static token => token.Value.IndexOf('=') < 1))
            {
                result.AddError($"The parameter '{token.Value}' requires a name and a value, for example --parameter Mark=W-12.");
            }
        });

        Add(_ids);
        Add(_parameters);
        _selection.AddTo(this);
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
        var response = await _model.SetAsync(new ParameterAssignment
        {
            Selection = _selection.GetValue(parseResult),
            ElementIds = parseResult.GetRequiredValue(_ids),
            Values = [..parseResult.GetRequiredValue(_parameters).Select(static text => text.Split('=', count: 2)).Select(static parts => KeyValuePair.Create(parts[0], parts[1]))]
        }, cancellationToken);

        return await CommandLine.WriteAsync(parseResult.InvocationConfiguration, response);
    }
}
