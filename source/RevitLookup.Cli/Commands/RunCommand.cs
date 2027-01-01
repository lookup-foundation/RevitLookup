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
///     Represents the command that runs a script.
/// </summary>
internal sealed class RunCommand : DocumentedCommand
{
    private readonly Argument<string[]> _arguments = new("arguments") { Arity = ArgumentArity.ZeroOrMore, Description = "The arguments of the script after '--'" };
    private readonly Option<bool> _commit = new("--commit") { Description = "Commit the changes of the script. Revit undoes them by default" };
    private readonly Argument<string> _file = new("file") { Description = "The C# file with top-level statements" };
    private readonly ModelOperations _model;
    private readonly TextWriter _progress;
    private readonly ModelOptions _selection = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="RunCommand" /> class.
    /// </summary>
    /// <param name="model">The open model.</param>
    /// <param name="progress">The writer of the line about the compilation.</param>
    public RunCommand(ModelOperations model, TextWriter progress) : base("run", "Run a C# script in Revit")
    {
        _model = model;
        _progress = progress;

        Add(_file);
        Add(_arguments);
        Add(_commit);
        _selection.AddTo(this);
        SetAction(RunAsync);
    }

    /// <inheritdoc />
    public override string Usage => "<file> [flags] [-- <arguments>...]";

    /// <inheritdoc />
    public override IReadOnlyList<string> Examples { get; } =
    [
        "revitlookup run check-walls.cs",
        "revitlookup run check-walls.cs --commit -- --level \"Level 1\""
    ];

    private async Task<int> RunAsync(ParseResult parseResult, CancellationToken cancellationToken)
    {
        var configuration = parseResult.InvocationConfiguration;

        var result = await _model.RunAsync(new ScriptCall
        {
            Selection = _selection.GetValue(parseResult),
            Path = parseResult.GetRequiredValue(_file),
            Arguments = parseResult.GetValue(_arguments) ?? [],
            ShouldCommit = parseResult.GetValue(_commit)
        }, configuration.Output, configuration.Error, _progress, cancellationToken);

        try
        {
            foreach (var message in result.Messages)
            {
                await configuration.Error.WriteLineAsync(message);
            }
        }
        catch (IOException)
        {
            // The exit code is the result of the script, and a repeated command would change the model twice
        }

        return result.ExitCode;
    }
}
