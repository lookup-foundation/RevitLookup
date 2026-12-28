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
using RevitLookup.Cli.Commands;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Reads the arguments of a call.
/// </summary>
internal sealed class ToolArguments
{
    private readonly Dictionary<string, JsonElement> _values;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ToolArguments" /> class.
    /// </summary>
    /// <param name="values">The arguments of the call, or <see langword="null" /> if the call has none.</param>
    /// <param name="schema">The JSON schema of the tool.</param>
    /// <exception cref="CommandException">The schema has no argument with one of the names, or the call has no required argument.</exception>
    /// <remarks>An argument with the value <c>null</c>, an empty list, or an empty object is equal to an omitted one.</remarks>
    public ToolArguments(IDictionary<string, JsonElement>? values, JsonElement schema)
    {
        _values = (values ?? new Dictionary<string, JsonElement>()).Where(static argument => HasValue(argument.Value)).ToDictionary();

        var names = schema.GetProperty("properties").EnumerateObject().Select(static property => property.Name).ToArray();
        if (_values.Keys.Except(names).FirstOrDefault() is { } unknownName)
        {
            throw new CommandException($"The argument '{unknownName}' is unknown. The arguments are: {string.Join(", ", names)}.");
        }

        if (schema.TryGetProperty("required", out var required) && required.EnumerateArray().Select(static name => name.GetString()!).Except(_values.Keys).FirstOrDefault() is { } missingName)
        {
            throw new CommandException($"The argument '{missingName}' is required.");
        }
    }

    /// <summary>
    ///     Reads a text.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The text, or <see langword="null" /> if the call doesn't have the argument.</returns>
    /// <exception cref="CommandException">The value is neither a text nor a number.</exception>
    public string? GetText(string name)
    {
        return _values.TryGetValue(name, out var value) ? ReadText(value, $"The argument '{name}' requires a text.") : null;
    }

    /// <summary>
    ///     Reads a list of texts.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The texts, or <see langword="null" /> if the call doesn't have the argument.</returns>
    /// <exception cref="CommandException">The value is not a list, or an item is neither a text nor a number.</exception>
    public IReadOnlyList<string>? GetTexts(string name)
    {
        if (!_values.TryGetValue(name, out var value))
        {
            return null;
        }

        var error = $"The argument '{name}' requires a list of texts.";

        return value.ValueKind is JsonValueKind.Array ? [..value.EnumerateArray().Select(item => ReadText(item, error))] : throw new CommandException(error);
    }

    /// <summary>
    ///     Reads a number of results.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <param name="defaultCount">The number for a call without the argument.</param>
    /// <returns>The number.</returns>
    /// <exception cref="CommandException">The value is not a whole number from 1.</exception>
    public int GetCount(string name, int defaultCount)
    {
        if (!_values.TryGetValue(name, out var value))
        {
            return defaultCount;
        }

        return value.ValueKind is JsonValueKind.Number && value.TryGetInt32(out var count) && count > 0 ? count : throw new CommandException($"The argument '{name}' requires a whole number from 1.");
    }

    /// <summary>
    ///     Reads a switch.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The value, or <see langword="false" /> if the call doesn't have the argument.</returns>
    /// <exception cref="CommandException">The value is neither <c>true</c> nor <c>false</c>.</exception>
    public bool IsSet(string name)
    {
        if (!_values.TryGetValue(name, out var value))
        {
            return false;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new CommandException($"The argument '{name}' requires true or false.")
        };
    }

    /// <summary>
    ///     Reads an object with texts.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The names and the values, or <see langword="null" /> if the call doesn't have the argument.</returns>
    /// <exception cref="CommandException">The value is not an object, or one of its values is neither a text nor a number.</exception>
    public IReadOnlyList<KeyValuePair<string, string>>? GetPairs(string name)
    {
        if (!_values.TryGetValue(name, out var value))
        {
            return null;
        }

        var error = $"The argument '{name}' requires an object with names and texts, for example {{ \"Mark\": \"W-12\" }}.";

        return value.ValueKind is JsonValueKind.Object ? [..value.EnumerateObject().Select(property => KeyValuePair.Create(property.Name, ReadText(property.Value, error)))] : throw new CommandException(error);
    }

    private static bool HasValue(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Null => false,
            JsonValueKind.Array => value.GetArrayLength() > 0,
            JsonValueKind.Object => value.GetPropertyCount() > 0,
            _ => true
        };
    }

    private static string ReadText(JsonElement value, string error)
    {
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString()!,
            JsonValueKind.Number => value.GetRawText(),
            _ => throw new CommandException(error)
        };
    }
}
