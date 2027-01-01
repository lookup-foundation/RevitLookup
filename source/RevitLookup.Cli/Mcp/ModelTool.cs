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

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Represents a tool that runs a command on the open model.
/// </summary>
internal abstract class ModelTool : McpServerTool
{
    /// <summary>
    ///     The argument that selects the fields of the JSON.
    /// </summary>
    public const string FieldsArgument = "fields";

    /// <summary>
    ///     The argument that limits the number of the results.
    /// </summary>
    public const string LimitArgument = "limit";

    /// <summary>
    ///     The argument that selects the session.
    /// </summary>
    public const string SessionArgument = "session";

    /// <summary>
    ///     The argument that selects the document.
    /// </summary>
    protected const string DocumentArgument = "document";

    /// <summary>
    ///     The JSON schema of the arguments that select the session and the document.
    /// </summary>
    protected const string SelectionProperties = $$"""
        "{{SessionArgument}}": { "type": "string", "description": "ID or Revit year from '{{SessionsTool.Name}}', if several are open" },
        "{{DocumentArgument}}": { "type": "string", "description": "Title of an open document, if not the active one" }
        """;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelTool" /> class.
    /// </summary>
    /// <param name="definition">The name, the description, the arguments, and the hints of the tool.</param>
    protected ModelTool(Tool definition)
    {
        ProtocolTool = definition;
    }

    /// <inheritdoc />
    public override Tool ProtocolTool { get; }

    /// <inheritdoc />
    public override IReadOnlyList<object> Metadata => [];

    /// <summary>
    ///     Gets the sentence that says how to read the rest of a cut response.
    /// </summary>
    protected abstract string ContinuationHint { get; }

    /// <inheritdoc />
    /// <remarks>If the command fails, the result has the error flag and the message with the next action.</remarks>
    public override async ValueTask<CallToolResult> InvokeAsync(RequestContext<CallToolRequestParams> request, CancellationToken cancellationToken = default)
    {
        try
        {
            var arguments = new ToolArguments(request.Params.Arguments, ProtocolTool.InputSchema);
            var response = await RunAsync(arguments, cancellationToken);

            return new CallToolResult { IsError = response.IsFailed, Content = [..ResponseText.Create(response, ContinuationHint).Select(static text => new TextContentBlock { Text = text })] };
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = ErrorMessage.Create(exception, ModelServer.Syntax) }] };
        }
    }

    /// <summary>
    ///     Runs the command.
    /// </summary>
    /// <param name="arguments">The arguments of the call.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the result of the command.
    /// </returns>
    protected abstract Task<ModelResponse> RunAsync(ToolArguments arguments, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the arguments that select the session and the document.
    /// </summary>
    /// <param name="arguments">The arguments of the call.</param>
    /// <returns>The Revit and the document.</returns>
    protected static ModelSelection GetSelection(ToolArguments arguments)
    {
        return new ModelSelection { Session = arguments.GetText(SessionArgument), Document = arguments.GetText(DocumentArgument) };
    }
}
