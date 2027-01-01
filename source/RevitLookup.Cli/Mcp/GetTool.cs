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
///     Represents the tool that reads objects and values.
/// </summary>
/// <param name="model">The open model.</param>
internal sealed class GetTool(ModelOperations model) : ModelTool(Definition)
{
    /// <summary>
    ///     The name of the tool.
    /// </summary>
    public const string Name = "get";

    private static readonly Tool Definition = new()
    {
        Name = Name,
        Description = """
            Reads elements of the open Revit model, their parameters, and the members of the Revit API.
            An object returns the table of its members, a member returns its value.
            Lengths of members are in feet, parameters are in project units.
            """,
        InputSchema = JsonElement.Parse($$"""
            {
                "type": "object",
                "properties": {
                    "paths": { "type": "array", "items": { "type": "string" }, "description": "Element ID and the members after it: 850211, 850211.WallType.Width, 850211.Parameters[\"Mark\"], 850211.WallType.GetCompoundStructure().GetLayers(). Selection returns the objects that the user selected in Revit" },
                    "{{FieldsArgument}}": { "type": "array", "items": { "type": "string" }, "description": "Return only these members of each object as JSON, for example Name or WallType.Width" },
                    "{{LimitArgument}}": { "type": "integer", "minimum": 1, "description": "Maximum number of items of a list. Default: {{LimitOption.DefaultLimit}}" },
                    {{SelectionProperties}}
                },
                "required": ["paths"]
            }
            """),
        Annotations = new ToolAnnotations { ReadOnlyHint = true, OpenWorldHint = false }
    };

    /// <inheritdoc />
    protected override string ContinuationHint => $"Read fewer paths in one call, or select the members with '{FieldsArgument}'.";

    /// <inheritdoc />
    protected override Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        return model.GetAsync(new ObjectQuery
        {
            Selection = GetSelection(arguments),
            Paths = arguments.GetTexts("paths")!,
            Fields = arguments.GetTexts(FieldsArgument),
            Limit = arguments.GetCount(LimitArgument, LimitOption.DefaultLimit)
        }, cancellationToken);
    }
}
