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
using RevitLookup.Cli.Members;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Paths;
using RevitLookup.Cli.Sessions;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the command that reads objects and values.
/// </summary>
internal sealed class GetCommand : DocumentedCommand
{
    private readonly JsonOption _json = new();
    private readonly LimitOption _limit = new("Maximum number of items of a list");
    private readonly ModelOptions _model;
    private readonly Argument<string[]> _paths = new("path") { Arity = ArgumentArity.OneOrMore, Description = "The ID of an element and the members after it. Parentheses of a method are optional" };

    /// <summary>
    ///     Initializes a new instance of the <see cref="GetCommand" /> class.
    /// </summary>
    /// <param name="connector">The connector to the open Revit processes.</param>
    public GetCommand(RevitConnector connector) : base("get", "Read an object by its path")
    {
        _model = new ModelOptions(connector);

        Add(_paths);
        Add(_limit);
        Add(_json);
        _model.AddTo(this);
        SetAction(RunAsync);
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Examples { get; } =
    [
        "revitlookup get 850211",
        "revitlookup get 850211.WallType.Width",
        "revitlookup get \"850211.Parameters['Mark']\"",
        "revitlookup get 850211 850218 --json WallType.Name,Width"
    ];

    private async Task<int> RunAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var configuration = parseResult.InvocationConfiguration;
        var limit = parseResult.GetValue(_limit);

        using var revit = await _model.ConnectAsync(parseResult, cancellationToken);
        var members = new MemberReader(revit.Client, limit);
        var values = await Task.WhenAll(parseResult.GetRequiredValue(_paths).Select(path => members.ReadPathAsync(PathText.Normalize(path), revit.DocumentId, cancellationToken)));

        if (_json.GetFields(parseResult) is { } fields)
        {
            var objects = await Task.WhenAll(values.Select(value => members.GetObjectsAsync(value, revit.DocumentId, cancellationToken)));
            await configuration.Output.WriteLineAsync(await members.FormatJsonAsync([..objects.SelectMany(static items => items)], fields, cancellationToken));
        }
        else
        {
            var texts = await Task.WhenAll(values.Select(value => members.FormatTextAsync(value, cancellationToken)));
            await configuration.Output.WriteAsync(string.Concat(texts));
        }

        foreach (var value in values)
        {
            if (value.Value is CollectionValue { ItemCount: var itemCount } && (itemCount > limit || itemCount == 0))
            {
                await configuration.Error.WriteLineAsync($"{value.Path}: {LimitOption.FormatCount(Math.Min(itemCount, limit), itemCount, "items")}");
            }
        }

        return CommandLine.Success;
    }
}
