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

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Represents the tool that runs a script.
/// </summary>
/// <param name="model">The open model.</param>
/// <remarks>The client asks the person for the confirmation because the hints of the tool declare a change of the model.</remarks>
internal sealed class RunTool(OpenModel model) : ModelTool(Definition)
{
    /// <summary>
    ///     The name of the tool.
    /// </summary>
    public const string Name = "run";

    /// <summary>
    ///     The argument that commits the changes of the script.
    /// </summary>
    public const string CommitArgument = "commit";

    private static readonly Tool Definition = new()
    {
        Name = Name,
        Description = "Runs a C# script inside Revit and returns its console output. The script is a .NET file-based program: top-level statements, 'args', and '#:package'. 'RevitContext.ActiveDocument' of the package Nice3point.Revit.Toolkit returns the open document. The script starts its transactions itself. 'value.Dump()' prints the members of an object, and 'walls.Dump(\"Name\", \"WallType.Width\")' prints the selected ones as JSON.",
        InputSchema = JsonElement.Parse($$"""
            {
                "type": "object",
                "properties": {
                    "script": { "type": "string", "description": "Absolute path of the .cs file" },
                    "arguments": { "type": "array", "items": { "type": "string" }, "description": "Values of 'args'" },
                    "{{CommitArgument}}": { "type": "boolean", "description": "Commit the changes of the script. Revit undoes them by default" },
                    {{SelectionProperties}}
                },
                "required": ["script"]
            }
            """),
        Annotations = new ToolAnnotations { ReadOnlyHint = false, DestructiveHint = true, IdempotentHint = false, OpenWorldHint = true }
    };

    /// <inheritdoc />
    protected override string RestAction => "Print fewer lines, or write the output to a file.";

    /// <inheritdoc />
    protected override async Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        var output = new OutputWriter();

        var result = await model.RunAsync(new ScriptCall
        {
            Selection = GetSelection(arguments),
            Path = arguments.GetText("script")!,
            Arguments = arguments.GetTexts("arguments") ?? [],
            ShouldCommit = arguments.IsSet(CommitArgument)
        }, output, output, cancellationToken);

        return new ModelResponse(output.ToString(), [..result.Messages, ..result.ExitCode == CommandLine.Success ? [] : new[] { $"The exit code of the script is {result.ExitCode}." }])
        {
            OmittedLength = output.OmittedLength,
            IsFailed = result.ExitCode != CommandLine.Success
        };
    }
}
