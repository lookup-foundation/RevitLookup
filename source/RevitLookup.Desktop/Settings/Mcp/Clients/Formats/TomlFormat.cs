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

using Tomlyn.Parsing;
using Tomlyn.Syntax;

namespace RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

/// <summary>
///     Represents a TOML file with each server in a table <c>[mcp_servers.name]</c>.
/// </summary>
internal sealed class TomlFormat : IClientFormat
{
    private const string ServersName = "mcp_servers";
    private const string ServerName = $"{ServersName}.{ServerEntry.Name}";
    private const string CommandKey = "command";
    private const string ArgumentsKey = "args";

    /// <inheritdoc />
    public ServerEntry? Read(string text)
    {
        var document = Parse(text);
        if (FindServerTable(document) is not { } table)
        {
            return FindServerNodes(document).Any() ? new ServerEntry(Command: null, []) : null;
        }

        var arguments = FindItem(table, ArgumentsKey)?.Value is ArraySyntax array ? array.Items.Select(static item => (item.Value as StringValueSyntax)?.Value ?? "") : [];

        return new ServerEntry((FindItem(table, CommandKey)?.Value as StringValueSyntax)?.Value, [..arguments]);
    }

    /// <inheritdoc />
    public string Write(string text, ServerEntry entry)
    {
        var document = Parse(text);
        if (document.KeyValues.Any(static item => GetName(item.Key) == ServersName))
        {
            throw new FormatException($"The settings file defines '{ServersName}' in one line. Replace the line with a table for each server and configure the client again.");
        }

        var command = new StringValueSyntax(entry.Command!).ToString();
        var arguments = $"[{string.Join(", ", entry.Arguments.Select(static argument => new StringValueSyntax(argument).ToString()))}]";

        if (Read(text) is { Command: not null } existingEntry)
        {
            return existingEntry.IsSameServer(entry) ? text : UpdateTable(text, FindServerTable(document)!, command, arguments);
        }

        text = Remove(text);
        var newLine = GetNewLine(text);
        var separator = text switch
        {
            "" => "",
            [.., '\n'] => newLine,
            _ => $"{newLine}{newLine}"
        };

        return $"{text}{separator}[{ServerName}]{newLine}{CommandKey} = {command}{newLine}{ArgumentsKey} = {arguments}{newLine}";
    }

    /// <inheritdoc />
    public string Remove(string text)
    {
        foreach (var node in FindServerNodes(Parse(text)).OrderByDescending(static node => node.Span.Start.Offset))
        {
            var start = node.Span.Start.Offset;
            var isAfterEmptyLine = text.AsSpan(0, start) is [.., '\n', '\n'] or [.., '\n', '\r', '\n'];
            if (node is TableSyntax && isAfterEmptyLine)
            {
                start = text.LastIndexOf('\n', start - 2) + 1;
            }

            text = text.Remove(start, node.Span.End.Offset + 1 - start);
        }

        return text;
    }

    private static string UpdateTable(string text, TableSyntax table, string command, string arguments)
    {
        var commandItem = FindItem(table, CommandKey)!;
        if (FindItem(table, ArgumentsKey) is { } argumentsItem)
        {
            (KeyValueSyntax Item, string Value)[] values = [(commandItem, command), (argumentsItem, arguments)];
            foreach (var (item, value) in values.OrderByDescending(static value => value.Item.Span.Start.Offset))
            {
                text = Replace(text, item.Value!, value);
            }

            return text;
        }

        return Replace(text, commandItem.Value!, $"{command}{GetNewLine(text)}{ArgumentsKey} = {arguments}");
    }

    private static string Replace(string text, SyntaxNode node, string value)
    {
        return $"{text[..node.Span.Start.Offset]}{value}{text[(node.Span.End.Offset + 1)..]}";
    }

    private static string GetNewLine(string text)
    {
        return text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
    }

    private static DocumentSyntax Parse(string text)
    {
        var document = SyntaxParser.Parse(text);

        return document.HasErrors
            ? throw new FormatException($"The settings file has an error in line {document.Diagnostics[0].Span.Start.Line + 1}. Correct the file and configure the client again.")
            : document;
    }

    private static TableSyntax? FindServerTable(DocumentSyntax document)
    {
        return document.Tables.OfType<TableSyntax>().FirstOrDefault(static table => GetName(table.Name) == ServerName);
    }

    private static KeyValueSyntax? FindItem(TableSyntax table, string key)
    {
        return table.Items.FirstOrDefault(item => GetName(item.Key) == key);
    }

    // The entry is a table with its nested tables, dotted keys, or an inline table
    private static IEnumerable<SyntaxNode> FindServerNodes(DocumentSyntax document)
    {
        var rootItems = document.KeyValues.Where(static item => IsServer(GetName(item.Key)));
        var serversItems = document.Tables.OfType<TableSyntax>()
            .Where(static table => GetName(table.Name) == ServersName)
            .SelectMany(static table => table.Items)
            .Where(static item => IsServer($"{ServersName}.{GetName(item.Key)}"));

        return [..rootItems, ..serversItems, ..document.Tables.Where(static table => IsServer(GetName(table.Name)))];
    }

    private static bool IsServer(string name)
    {
        return name == ServerName || name.StartsWith($"{ServerName}.", StringComparison.Ordinal);
    }

    private static string GetName(KeySyntax? key)
    {
        return key is null ? "" : string.Join('.', key.DotKeys.Select(static item => item.Key).Prepend(key.Key).Select(static part => part is StringValueSyntax text ? text.Value : (part as BareKeySyntax)?.Key?.Text));
    }
}
