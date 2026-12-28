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
using System.Text.RegularExpressions;
using RevitLookup.Cli.Members;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Sessions;
using RevitLookup.Contracts.Search;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command that finds elements.
/// </summary>
internal sealed partial class FindCommand : DocumentedCommand
{
    private readonly Option<string?> _category = new("--category") { HelpName = "name", Description = "Find the elements of this category" };
    private readonly Option<string?> _class = new("--class") { HelpName = "name", Description = "Find the elements of this class of the Revit API" };
    private readonly Option<string[]> _conditions = new("--where") { HelpName = "condition", Description = "Compare a parameter in the units of the project. Repeat the flag to add a condition" };
    private readonly JsonOption _json = new();
    private readonly Option<string?> _level = new("--level") { HelpName = "name", Description = "Find the elements on this level" };
    private readonly LimitOption _limit = new("Maximum number of elements");
    private readonly ModelOptions _model;
    private readonly Argument<string?> _text = new("text") { Arity = ArgumentArity.ZeroOrOne, Description = "The text that the name of the element contains" };

    /// <summary>
    ///     Initializes a new instance of the <see cref="FindCommand" /> class.
    /// </summary>
    /// <param name="connector">The connector to the open Revit processes.</param>
    public FindCommand(RevitConnector connector) : base("find", "Find elements in the open document")
    {
        _model = new ModelOptions(connector);

        _conditions.Validators.Add(static result =>
        {
            foreach (var token in result.Tokens.Where(static token => !ConditionPattern.IsMatch(token.Value)))
            {
                result.AddError($"The condition '{token.Value}' requires a parameter, a sign (= != > >= < <=), and a value, for example --where \"Length > 5000\".");
            }
        });

        Add(_text);
        Add(_category);
        Add(_class);
        Add(_level);
        Add(_conditions);
        Add(_limit);
        Add(_json);
        _model.AddTo(this);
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
        var configuration = parseResult.InvocationConfiguration;
        var limit = parseResult.GetValue(_limit);

        using var revit = await _model.ConnectAsync(parseResult, cancellationToken);
        var result = await revit.Client.Search.FindAsync(new FindElementsRequest
        {
            DocumentId = revit.DocumentId,
            Text = parseResult.GetValue(_text),
            Category = parseResult.GetValue(_category),
            Class = parseResult.GetValue(_class),
            Level = parseResult.GetValue(_level),
            Conditions = parseResult.GetValue(_conditions) ?? [],
            Skip = 0,
            Take = limit
        }, cancellationToken);

        if (_json.GetFields(parseResult) is { } fields)
        {
            var members = new MemberReader(revit.Client, limit);
            await configuration.Output.WriteLineAsync(await members.FormatJsonAsync(result.Objects, fields, cancellationToken));
        }
        else if (result.Objects.Count > 0)
        {
            await configuration.Output.WriteAsync(TextTable.Format(["ID", "NAME", "CLASS"], result.Objects.Select(static element => new[] { element.Path, element.Name, TypeName.Shorten(element.Type) })));
        }

        if (result.Objects.Count < result.TotalCount || result.TotalCount == 0)
        {
            await configuration.Error.WriteLineAsync(LimitOption.FormatCount(result.Objects.Count, result.TotalCount, "elements"));
        }

        return CommandLine.Success;
    }

    [GeneratedRegex("^[^<>=!]*[^<>=!\\s][^<>=!]*(?:[<>]=?|!?=)")]
    private static partial Regex ConditionPattern { get; }
}
