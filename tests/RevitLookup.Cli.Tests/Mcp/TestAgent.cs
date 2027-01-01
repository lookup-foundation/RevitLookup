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
using RevitLookup.Ipc.Mcp;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Cli.Tests.Mcp;

/// <summary>
///     Represents an AI client that asks the person before it calls a tool that changes data.
/// </summary>
internal sealed class TestAgent : IAsyncDisposable
{
    private readonly string _settingsFolder;
    private readonly Func<Task> _stopServer;

    private TestAgent(McpClient client, string settingsFolder, Func<Task> stopServer)
    {
        Client = client;
        _settingsFolder = settingsFolder;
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
    /// <param name="revitVersion">The version that the server finds.</param>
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
    /// <param name="revitVersions">The versions that the server finds.</param>
    /// <param name="timeProvider">The clock of the time limit for a background process.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="settings">The content of the settings file before the start of the server, or <see langword="null" /> for a missing file.</param>
    /// <param name="protocolVersion">The revision of the protocol that the client requires, or <see langword="null" /> for the latest one.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the client.
    /// </returns>
    public static async Task<TestAgent> ConnectAsync(IReadOnlyList<string> revitVersions, TimeProvider timeProvider, CancellationToken cancellationToken, string? settings = null, string? protocolVersion = null)
    {
        var folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
        if (settings is not null)
        {
            await WriteSettingsAsync(folder.FullName, settings, cancellationToken);
        }

        var requests = new Pipe();
        var responses = new Pipe();
        var transport = new StreamServerTransport(requests.Reader.AsStream(), responses.Writer.AsStream());
        var server = ModelServer.RunAsync(transport, new RevitConnector(() => revitVersions, timeProvider), folder.FullName, CancellationToken.None);
        var client = await McpClient.CreateAsync(new StreamClientTransport(requests.Writer.AsStream(), responses.Reader.AsStream()), new McpClientOptions { ProtocolVersion = protocolVersion }, cancellationToken: cancellationToken);

        return new TestAgent(client, folder.FullName, async () =>
        {
            await requests.Writer.CompleteAsync();
            await server;
            folder.Delete(recursive: true);
        });
    }

    /// <summary>
    ///     Starts the executable of the command line and connects to its standard input and output.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="productFolder">The folder with the settings of the server, or <see langword="null" /> for the folder of all tests.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the client.
    /// </returns>
    public static async Task<TestAgent> StartAsync(CancellationToken cancellationToken, ProductFolderOptions? productFolder = null)
    {
        productFolder ??= ProductFolderOptions.FromEnvironment(BuildEnvironment.Name);
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = CliExecutable.Path,
            Arguments = ["mcp"],
            EnvironmentVariables = new Dictionary<string, string?> { [ProductFolderOptions.NameVariable] = productFolder.Name }
        });

        return new TestAgent(await McpClient.CreateAsync(transport, cancellationToken: cancellationToken), productFolder.RoamingDataPath, static () => Task.CompletedTask);
    }

    /// <summary>
    ///     Replaces the settings file of a server in one step, as the window does.
    /// </summary>
    /// <param name="folder">The folder with the settings of the server.</param>
    /// <param name="settings">The content of the file.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    public static async Task WriteSettingsAsync(string folder, string settings, CancellationToken cancellationToken)
    {
        var path = Path.Combine(Directory.CreateDirectory(folder).FullName, McpServerSettings.FileName);
        await File.WriteAllTextAsync($"{path}.tmp", settings, cancellationToken);
        File.Move($"{path}.tmp", path, overwrite: true);
    }

    /// <summary>
    ///     Replaces the settings file of the connected server.
    /// </summary>
    /// <param name="settings">The content of the file.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    public Task WriteSettingsAsync(string settings, CancellationToken cancellationToken)
    {
        return WriteSettingsAsync(_settingsFolder, settings, cancellationToken);
    }

    /// <summary>
    ///     Deletes the settings file of the connected server.
    /// </summary>
    public void DeleteSettings()
    {
        File.Delete(Path.Combine(_settingsFolder, McpServerSettings.FileName));
    }

    /// <summary>
    ///     Lists the names of the tools that the server exposes.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the names.
    /// </returns>
    public async Task<string[]> ListToolsAsync(CancellationToken cancellationToken)
    {
        var tools = await Client.ListToolsAsync(cancellationToken: cancellationToken);

        return [..tools.Select(static tool => tool.Name)];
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
