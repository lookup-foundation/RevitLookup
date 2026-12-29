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

using System.IO.Pipelines;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RevitLookup.Cli.Mcp;
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Tests.Mcp;

/// <summary>
///     Represents an AI client that asks the person before it calls a tool that changes data.
/// </summary>
internal sealed class TestAgent : IAsyncDisposable
{
    private readonly Func<Task> _stopServer;

    private TestAgent(McpClient client, Func<Task> stopServer)
    {
        Client = client;
        _stopServer = stopServer;
    }

    /// <summary>
    ///     Gets the connection to the server.
    /// </summary>
    public McpClient Client { get; }

    /// <summary>
    ///     Gets the names of the tools for which the client asked the person.
    /// </summary>
    public List<string> Requests { get; } = [];

    /// <summary>
    ///     Gets or initializes a value indicating whether the person confirms a change.
    /// </summary>
    public bool IsChangeConfirmed { get; set; } = true;

    /// <summary>
    ///     Connects to a server in the process of the test.
    /// </summary>
    /// <param name="revitVersion">The version to which the server is limited.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the client.
    /// </returns>
    public static Task<TestAgent> ConnectAsync(string revitVersion, CancellationToken cancellationToken)
    {
        return ConnectAsync([revitVersion], TimeProvider.System, cancellationToken);
    }

    /// <summary>
    ///     Connects to a server in the process of the test.
    /// </summary>
    /// <param name="revitVersions">The versions to which the server is limited.</param>
    /// <param name="timeProvider">The clock of the time limit for a background process.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the client.
    /// </returns>
    public static async Task<TestAgent> ConnectAsync(IReadOnlyList<string> revitVersions, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var requests = new Pipe();
        var responses = new Pipe();
        var transport = new StreamServerTransport(requests.Reader.AsStream(), responses.Writer.AsStream());
        var server = ModelServer.RunAsync(transport, new RevitConnector(revitVersions, timeProvider), CancellationToken.None);
        var client = await McpClient.CreateAsync(new StreamClientTransport(requests.Writer.AsStream(), responses.Reader.AsStream()), cancellationToken: cancellationToken);

        return new TestAgent(client, async () =>
        {
            await requests.Writer.CompleteAsync();
            await server;
        });
    }

    /// <summary>
    ///     Starts the executable and connects to its standard input and output.
    /// </summary>
    /// <param name="variables">The environment variables of the executable.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="executablePath">The path of the executable, or <see langword="null" /> for the command line.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the client.
    /// </returns>
    public static async Task<TestAgent> StartAsync(Dictionary<string, string?> variables, CancellationToken cancellationToken, string? executablePath = null)
    {
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = executablePath ?? CliExecutable.Path,
            Arguments = ["mcp"],
            EnvironmentVariables = variables
        });

        return new TestAgent(await McpClient.CreateAsync(transport, cancellationToken: cancellationToken), static () => Task.CompletedTask);
    }

    /// <summary>
    ///     Calls a tool. The client asks the person first if the hints of the tool don't exclude a change.
    /// </summary>
    /// <param name="name">The name of the tool.</param>
    /// <param name="arguments">The JSON object with the arguments.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous call.
    ///     The task result contains the result of the tool, or <see langword="null" /> if the person declined the change.
    /// </returns>
    public async Task<CallToolResult?> CallAsync(string name, string arguments, CancellationToken cancellationToken)
    {
        var tools = await Client.ListToolsAsync(cancellationToken: cancellationToken);
        var hints = tools.Single(tool => tool.Name == name).ProtocolTool.Annotations;

        if (hints is not { ReadOnlyHint: true } && hints is not { DestructiveHint: false })
        {
            Requests.Add(name);

            if (!IsChangeConfirmed)
            {
                return null;
            }
        }

        using var document = JsonDocument.Parse(arguments);
        var values = document.RootElement.EnumerateObject().ToDictionary(static property => property.Name, static property => property.Value.Clone());

        return await Client.CallToolAsync(new CallToolRequestParams { Name = name, Arguments = values }, cancellationToken);
    }

    /// <summary>
    ///     Calls a tool and reads the texts of its result.
    /// </summary>
    /// <param name="name">The name of the tool.</param>
    /// <param name="arguments">The JSON object with the arguments.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous call.
    ///     The task result contains the error flag and the texts.
    /// </returns>
    public async Task<ToolTexts> CallForTextsAsync(string name, string arguments, CancellationToken cancellationToken)
    {
        var result = await CallAsync(name, arguments, cancellationToken);

        return new ToolTexts(result!.IsError is true, [..result.Content.Cast<TextContentBlock>().Select(static block => block.Text)]);
    }

    /// <inheritdoc />
    /// <remarks>The server ends when its input is closed.</remarks>
    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        await _stopServer();
    }
}
