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
///     Represents the command that reads objects and values.
/// </summary>
internal sealed class GetCommand : DocumentedCommand
{
    private readonly JsonOption _json = new();
    private readonly LimitOption _limit = new("Maximum number of items of a list");
    private readonly ModelOperations _model;
    private readonly Argument<string[]> _paths = new("path") { Arity = ArgumentArity.OneOrMore, Description = "The ID of an element or Selection for the selected objects, and the members after it. Parentheses of a method are optional" };
    private readonly ModelOptions _selection = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="GetCommand" /> class.
    /// </summary>
    /// <param name="model">The open model.</param>
    public GetCommand(ModelOperations model) : base("get", "Read members of elements by their IDs")
    {
        _model = model;

        Add(_paths);
        Add(_limit);
        Add(_json);
        _selection.AddTo(this);
        SetAction(RunAsync);
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Examples { get; } =
    [
        "revitlookup get 850211",
        "revitlookup get 850211.WallType.Width",
        "revitlookup get \"850211.Parameters['Mark']\"",
        "revitlookup get Selection",
        "revitlookup get 850211 850218 --json WallType.Name,Width"
    ];

    private async Task<int> RunAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var response = await _model.GetAsync(new ObjectQuery
        {
            Selection = _selection.GetValue(parseResult),
            Paths = parseResult.GetRequiredValue(_paths),
            Fields = _json.GetFields(parseResult),
            Limit = parseResult.GetValue(_limit)
        }, cancellationToken);

        return await CommandLine.WriteAsync(parseResult.InvocationConfiguration, response);
    }
}
