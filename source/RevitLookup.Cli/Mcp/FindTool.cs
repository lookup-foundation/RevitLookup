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
///     Represents the tool that finds elements.
/// </summary>
/// <param name="model">The open model.</param>
internal sealed class FindTool(ModelOperations model) : ModelTool(Definition)
{
    /// <summary>
    ///     The name of the tool.
    /// </summary>
    public const string Name = "find";

    private static readonly Tool Definition = new()
    {
        Name = Name,
        Description = "Finds elements of the open Revit model that meet all conditions. Returns the ID, the name, and the class of each element.",
        InputSchema = JsonElement.Parse($$"""
            {
                "type": "object",
                "properties": {
                    "text": { "type": "string", "description": "Text in the element name" },
                    "category": { "type": "string", "description": "Category name, for example Walls" },
                    "class": { "type": "string", "description": "Revit API class, for example Wall" },
                    "level": { "type": "string", "description": "Level name" },
                    "where": { "type": "array", "items": { "type": "string" }, "description": "Comparisons (= != > >= < <=) of a parameter in project units, for example Length > 5000" },
                    "{{FieldsArgument}}": { "type": "array", "items": { "type": "string" }, "description": "Return these members as JSON, for example WallType.Name or Parameters[\"Mark\"]" },
                    "{{LimitArgument}}": { "type": "integer", "minimum": 1, "description": "Maximum number of elements. Default: {{LimitOption.DefaultLimit}}" },
                    {{SelectionProperties}}
                }
            }
            """),
        Annotations = new ToolAnnotations { ReadOnlyHint = true, OpenWorldHint = false }
    };

    /// <inheritdoc />
    protected override string ContinuationHint => "Add conditions to find the remaining elements.";

    /// <inheritdoc />
    protected override Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        var conditions = arguments.GetTexts("where") ?? [];
        if (conditions.Select(SearchCondition.Validate).OfType<string>().FirstOrDefault() is { } error)
        {
            throw new CommandException(error);
        }

        return model.FindAsync(new ElementQuery
        {
            Selection = GetSelection(arguments),
            Text = arguments.GetText("text"),
            Category = arguments.GetText("category"),
            Class = arguments.GetText("class"),
            Level = arguments.GetText("level"),
            Conditions = conditions,
            Fields = arguments.GetTexts(FieldsArgument),
            Limit = arguments.GetCount(LimitArgument, LimitOption.DefaultLimit)
        }, cancellationToken);
    }
}
