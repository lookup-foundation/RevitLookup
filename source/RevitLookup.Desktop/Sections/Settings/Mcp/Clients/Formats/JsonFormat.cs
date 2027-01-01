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
using System.Text.Json.Nodes;

namespace RevitLookup.Desktop.Sections.Settings.Mcp.Clients.Formats;

/// <summary>
///     Represents a JSON file with the servers in one object.
/// </summary>
internal sealed class JsonFormat : IClientFormat
{
    private const string CommandProperty = "command";
    private const string ArgumentsProperty = "args";

    private static readonly JsonDocumentOptions DocumentOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>
    ///     Gets or initializes the name of the object with the servers.
    /// </summary>
    /// <value>Defaults to <c>mcpServers</c>.</value>
    public string ServersProperty { get; init; } = "mcpServers";

    /// <summary>
    ///     Gets or initializes a value indicating whether a new entry has the type of its transport.
    /// </summary>
    public bool HasType { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether a new entry has the list of the tools that the client uses.
    /// </summary>
    public bool HasTools { get; init; }

    /// <inheritdoc />
    public ServerEntry? Read(string text)
    {
        return FindEntry(text) is { } entry ? ReadEntry(entry) : null;
    }

    /// <inheritdoc />
    public string Write(string text, ServerEntry entry)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            text = "{}\n";
        }

        if (FindEntry(text) is { } existingEntry && ReadEntry(existingEntry) is { Command: not null } existingServer)
        {
            return existingServer.IsSameServer(entry) ? text : UpdateEntry(text, entry);
        }

        if (!HasServers(text))
        {
            text = JsonObjectText.Find(text, ServersProperty).Set(new JsonObject());
        }

        return JsonObjectText.Find(text, ServersProperty, ServerEntry.Name).Set(CreateEntry(entry));
    }

    /// <inheritdoc />
    public string Remove(string text)
    {
        return FindEntry(text) is null ? text : JsonObjectText.Find(text, ServersProperty, ServerEntry.Name).Remove();
    }

    private string UpdateEntry(string text, ServerEntry entry)
    {
        text = JsonObjectText.Find(text, ServersProperty, ServerEntry.Name, CommandProperty).Set(entry.Command!);

        return JsonObjectText.Find(text, ServersProperty, ServerEntry.Name, ArgumentsProperty).Set(CreateArguments(entry));
    }

    private JsonObject CreateEntry(ServerEntry entry)
    {
        var node = new JsonObject();
        if (HasType)
        {
            node["type"] = "stdio";
        }

        node[CommandProperty] = entry.Command;
        node[ArgumentsProperty] = CreateArguments(entry);
        if (HasTools)
        {
            node["tools"] = new JsonArray("*");
        }

        return node;
    }

    private static JsonArray CreateArguments(ServerEntry entry)
    {
        return new JsonArray([..entry.Arguments.Select(static argument => JsonValue.Create(argument))]);
    }

    private static ServerEntry ReadEntry(JsonElement entry)
    {
        if (entry.ValueKind is not JsonValueKind.Object)
        {
            return new ServerEntry(Command: null, []);
        }

        var command = entry.TryGetProperty(CommandProperty, out var commandValue) && commandValue.ValueKind is JsonValueKind.String ? commandValue.GetString() : null;
        var arguments = entry.TryGetProperty(ArgumentsProperty, out var argumentsValue) && argumentsValue.ValueKind is JsonValueKind.Array ? argumentsValue.EnumerateArray().Select(static argument => argument.ToString()) : [];

        return new ServerEntry(command, [..arguments]);
    }

    private JsonElement? FindEntry(string text)
    {
        return FindServers(text) is { } servers && servers.TryGetProperty(ServerEntry.Name, out var entry) ? entry : null;
    }

    private bool HasServers(string text)
    {
        return FindServers(text) is not null;
    }

    private JsonElement? FindServers(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var root = Parse(text);
        if (root.ValueKind is not JsonValueKind.Object)
        {
            throw new FormatException("Can't read the settings file: it must contain a JSON object");
        }

        if (!root.TryGetProperty(ServersProperty, out var servers))
        {
            return null;
        }

        return servers.ValueKind is JsonValueKind.Object ? servers : throw new FormatException($"Can't read the settings file: {ServersProperty} must be an object");
    }

    private static JsonElement Parse(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text, DocumentOptions);

            return document.RootElement.Clone();
        }
        catch (JsonException exception)
        {
            throw new FormatException($"Can't read the settings file: error in line {exception.LineNumber + 1}", exception);
        }
    }
}
