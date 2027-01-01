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
///     Represents the command that finds elements.
/// </summary>
internal sealed class FindCommand : DocumentedCommand
{
    private readonly Option<string?> _category = new("--category") { HelpName = "name", Description = "Find the elements of this category" };
    private readonly Option<string?> _class = new("--class") { HelpName = "name", Description = "Find the elements of this class of the Revit API" };
    private readonly Option<string[]> _conditions = new("--where") { HelpName = "condition", Description = "Compare a parameter in the units of the project. Repeat the flag to add a condition" };
    private readonly JsonOption _json = new();
    private readonly Option<string?> _level = new("--level") { HelpName = "name", Description = "Find the elements on this level" };
    private readonly LimitOption _limit = new("Maximum number of elements");
    private readonly ModelOperations _model;
    private readonly ModelOptions _selection = new();
    private readonly Argument<string?> _text = new("text") { Arity = ArgumentArity.ZeroOrOne, Description = "The text that the name of the element contains" };

    /// <summary>
    ///     Initializes a new instance of the <see cref="FindCommand" /> class.
    /// </summary>
    /// <param name="model">The open model.</param>
    public FindCommand(ModelOperations model) : base("find", "Find elements in the open document")
    {
        _model = model;

        _conditions.Validators.Add(static result =>
        {
            foreach (var error in result.Tokens.Select(static token => SearchCondition.Validate(token.Value)).OfType<string>())
            {
                result.AddError(error);
            }
        });

        Add(_text);
        Add(_category);
        Add(_class);
        Add(_level);
        Add(_conditions);
        Add(_limit);
        Add(_json);
        _selection.AddTo(this);
        SetAction(RunAsync);
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Examples { get; } =
    [
        "revitlookup find \"Brick\" --category Walls --level \"Level 1\"",
        "revitlookup find --category Walls --where \"Length > 5000\" --limit 50",
        "revitlookup find --class Wall --json WallType.Name,Width"
    ];

    private async Task<int> RunAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var response = await _model.FindAsync(new ElementQuery
        {
            Selection = _selection.GetValue(parseResult),
            Text = parseResult.GetValue(_text),
            Category = parseResult.GetValue(_category),
            Class = parseResult.GetValue(_class),
            Level = parseResult.GetValue(_level),
            Conditions = parseResult.GetValue(_conditions) ?? [],
            Fields = _json.GetFields(parseResult),
            Limit = parseResult.GetValue(_limit)
        }, cancellationToken);

        return await CommandLine.WriteAsync(parseResult.InvocationConfiguration, response);
    }
}
