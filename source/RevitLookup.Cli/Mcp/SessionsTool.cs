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
using RevitLookup.Cli.Model;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Represents the tool that lists the open Revit processes.
/// </summary>
/// <param name="model">The open model.</param>
internal sealed class SessionsTool(ModelOperations model) : ModelTool(Definition)
{
    /// <summary>
    ///     The name of the tool.
    /// </summary>
    public const string Name = "sessions";

    private static readonly Tool Definition = new()
    {
        Name = Name,
        Description = "Lists the running Revit sessions and their open documents, and marks the active document of each session.",
        InputSchema = JsonElement.Parse("""{ "type": "object", "properties": {} }"""),
        Annotations = new ToolAnnotations { ReadOnlyHint = true, OpenWorldHint = false }
    };

    /// <inheritdoc />
    protected override string ContinuationHint => "Close the sessions that the task doesn't require.";

    /// <inheritdoc />
    protected override Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        return model.ListSessionsAsync(fields: null, cancellationToken);
    }
}
