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

using System.Text.Json;
using ModelContextProtocol.Protocol;
using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Scripts;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Represents the tool that runs a script.
/// </summary>
/// <param name="model">The open model.</param>
/// <remarks>The client asks the person for the confirmation because the hints of the tool declare a change of the model.</remarks>
internal sealed class RunTool(ModelOperations model) : ModelTool(Definition)
{
    /// <summary>
    ///     The name of the tool.
    /// </summary>
    public const string Name = "run";

    /// <summary>
    ///     The argument that commits the changes of the script.
    /// </summary>
    public const string CommitArgument = "commit";

    private const string CodeArgument = "code";
    private const string ScriptArgument = "script";

    private static readonly Tool Definition = new()
    {
        Name = Name,
        Description = "Runs a C# script inside Revit and returns its console output. The script is a .NET file-based program: top-level statements, 'args', and '#:package'. 'RevitContext.ActiveDocument' of the package Nice3point.Revit.Toolkit returns the open document. The script starts its transactions itself. 'value.Dump()' prints the members of an object, and 'walls.Dump(\"Name\", \"WallType.Width\")' prints the selected ones as JSON.",
        InputSchema = JsonElement.Parse($$"""
            {
                "type": "object",
                "properties": {
                    "{{ScriptArgument}}": { "type": "string", "description": "Absolute path of a .cs file. A call has either '{{ScriptArgument}}' or '{{CodeArgument}}'" },
                    "{{CodeArgument}}": { "type": "string", "description": "C# code of the script, without a file" },
                    "arguments": { "type": "array", "items": { "type": "string" }, "description": "Values of 'args'" },
                    "{{CommitArgument}}": { "type": "boolean", "description": "Commit the changes of the script. Revit undoes them by default" },
                    {{SelectionProperties}}
                }
            }
            """),
        Annotations = new ToolAnnotations { ReadOnlyHint = false, DestructiveHint = true, IdempotentHint = false, OpenWorldHint = true }
    };

    /// <inheritdoc />
    protected override string ContinuationHint => "Print fewer lines, or write the output to a file.";

    /// <inheritdoc />
    protected override async Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        switch (arguments.GetText(ScriptArgument), arguments.GetText(CodeArgument))
        {
            case ({ } path, null):
                return await RunAsync(path, arguments, cancellationToken);
            case (null, { } code):
                using (var file = await TemporaryScript.CreateAsync(code, cancellationToken))
                {
                    return await RunCodeAsync(file.Path, arguments, cancellationToken);
                }
            default:
                throw new CommandException($"The tool requires one of the arguments '{ScriptArgument}' and '{CodeArgument}'.");
        }
    }

    /// <summary>
    ///     Runs the temporary file with the code of a call.
    /// </summary>
    /// <remarks>The call contains no path, therefore the position of an error contains the name of the argument.</remarks>
    private async Task<ModelResponse> RunCodeAsync(string path, ToolArguments arguments, CancellationToken cancellationToken)
    {
        try
        {
            var response = await RunAsync(path, arguments, cancellationToken);

            return response with { Messages = [..response.Messages.Select(message => message.Replace(path, CodeArgument))] };
        }
        catch (CommandException exception)
        {
            throw new CommandException(exception.Message.Replace(path, CodeArgument));
        }
    }

    private async Task<ModelResponse> RunAsync(string path, ToolArguments arguments, CancellationToken cancellationToken)
    {
        var output = new OutputWriter();

        var result = await model.RunAsync(new ScriptCall
        {
            Selection = GetSelection(arguments),
            Path = path,
            Arguments = arguments.GetTexts("arguments") ?? [],
            ShouldCommit = arguments.GetFlag(CommitArgument)
        }, output, output, TextWriter.Null, cancellationToken);

        return new ModelResponse(output.ToString(), [..result.Messages, ..result.ExitCode == CommandLine.Success ? [] : new[] { $"The exit code of the script is {result.ExitCode}." }])
        {
            OmittedLength = output.OmittedLength,
            IsFailed = result.ExitCode != CommandLine.Success
        };
    }
}
