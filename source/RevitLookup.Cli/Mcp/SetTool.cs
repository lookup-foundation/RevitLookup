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
///     Represents the tool that changes the parameters of elements.
/// </summary>
/// <param name="model">The open model.</param>
/// <remarks>The client asks the person for the confirmation because the hints of the tool declare a change of the model.</remarks>
internal sealed class SetTool(ModelOperations model) : ModelTool(Definition)
{
    /// <summary>
    ///     The name of the tool.
    /// </summary>
    public const string Name = "set";

    private static readonly Tool Definition = new()
    {
        Name = Name,
        Description = "Writes parameters of elements of the open Revit model in one transaction. If Revit rejects one value, every parameter has its previous value.",
        InputSchema = JsonElement.Parse($$"""
            {
                "type": "object",
                "properties": {
                    "ids": { "type": "array", "items": { "type": "integer" }, "description": "Element IDs" },
                    "parameters": { "type": "object", "additionalProperties": { "type": "string" }, "description": "Parameter names and new values in project units, for example { \"Mark\": \"W-12\" }" },
                    {{SelectionProperties}}
                },
                "required": ["ids", "parameters"]
            }
            """),
        Annotations = new ToolAnnotations { ReadOnlyHint = false, DestructiveHint = true, IdempotentHint = true, OpenWorldHint = false }
    };

    /// <inheritdoc />
    protected override string ContinuationHint => $"Read the remaining values with '{GetTool.Name}'.";

    /// <inheritdoc />
    protected override Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        return model.SetAsync(new ParameterAssignment
        {
            Selection = GetSelection(arguments),
            ElementIds = arguments.GetTexts("ids")!,
            Values = arguments.GetPairs("parameters")!
        }, cancellationToken);
    }
}
