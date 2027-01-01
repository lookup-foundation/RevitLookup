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

using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RevitLookup.Desktop.Sections.Settings.Mcp.Clients.Formats;

/// <summary>
///     Represents an object in the text of a JSON file with the place of one of its properties.
/// </summary>
/// <remarks>The text can have comments and trailing commas. A change preserves the text around the property.</remarks>
internal sealed class JsonObjectText
{
    private const int DefaultIndentSize = 2;

    private static readonly JsonReaderOptions ReaderOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private readonly string _text;
    private readonly string _propertyName;
    private readonly int _depth;

    private int _start;
    private int _end;
    private int? _lastValueEnd;
    private int? _previousValueEnd;
    private Range? _property;
    private Range _value;

    private JsonObjectText(string text, string propertyName, int depth)
    {
        _text = text;
        _propertyName = propertyName;
        _depth = depth;
    }

    private string NewLine => _text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

    /// <summary>
    ///     Finds a property by its path from the root of a text.
    /// </summary>
    /// <param name="text">The text of a JSON file.</param>
    /// <param name="path">The names of the objects from the root and the name of the property.</param>
    /// <returns>The object that contains the property or can contain it.</returns>
    /// <exception cref="InvalidOperationException">The root or a value above the property is not an object, or an object on the path is missing.</exception>
    public static JsonObjectText Find(string text, params ReadOnlySpan<string> path)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var (start, length) = (0, bytes.Length);

        for (var depth = 1;; depth++)
        {
            var place = new JsonObjectText(text, path[depth - 1], depth);
            var value = place.Read(bytes, start, length);
            if (depth == path.Length)
            {
                return place;
            }

            (start, length) = value ?? throw new InvalidOperationException($"The property '{path[depth - 1]}' is missing.");
        }
    }

    /// <summary>
    ///     Sets the value of the property.
    /// </summary>
    /// <param name="value">The new value.</param>
    /// <returns>The text of the file with the value.</returns>
    /// <remarks>An added property is the last one of the object.</remarks>
    public string Set(JsonNode value)
    {
        var indent = ReadIndent();
        var valueText = Format(value, indent);
        if (_property is not null)
        {
            return $"{_text[.._value.Start]}{valueText}{_text[_value.End..]}";
        }

        var contentEnd = _text.AsSpan(0, _end).TrimEnd().Length;
        var closing = _text[contentEnd.._end];
        if (!closing.Contains('\n'))
        {
            closing = $"{NewLine}{Repeat(indent, _depth - 1)}";
        }

        var hasTrailingComma = _lastValueEnd is { } valueEnd && FindComma(valueEnd, _end) is not null;
        var property = $"{NewLine}{Repeat(indent, _depth)}\"{JsonEncodedText.Encode(_propertyName, JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\": {valueText}{(hasTrailingComma ? "," : string.Empty)}";
        var text = $"{_text[..contentEnd]}{property}{closing}{_text[_end..]}";

        return _lastValueEnd is null || hasTrailingComma ? text : text.Insert(_lastValueEnd.Value, ",");
    }

    /// <summary>
    ///     Removes the property.
    /// </summary>
    /// <returns>The text of the file without the property.</returns>
    public string Remove()
    {
        if (_property is not { } property)
        {
            return _text;
        }

        var (start, end) = (property.Start.Value, property.End.Value);
        var nextComma = FindComma(end, _end);
        var previousComma = nextComma is null && _previousValueEnd is { } previousValueEnd ? FindComma(previousValueEnd, start) : null;
        if (nextComma is not null)
        {
            end = nextComma.Value + 1;
        }

        var lineStart = _text.AsSpan(0, start).TrimEnd(" \t").Length;
        var lineEnd = _text.Length - _text.AsSpan(end).TrimStart(" \t\r").Length;
        if (_text[lineStart - 1] is '\n' && _text[lineEnd] is '\n')
        {
            (start, end) = (lineStart, lineEnd + 1);
        }

        var before = _text[(_start + 1)..start];
        var after = _text[end.._end];
        if (previousComma is not null)
        {
            before = before.Remove(previousComma.Value - _start - 1, count: 1);
        }

        var content = $"{before}{after}";

        return $"{_text[..(_start + 1)]}{(string.IsNullOrWhiteSpace(content) ? string.Empty : content)}{_text[_end..]}";
    }

    private (int Start, int Length)? Read(byte[] bytes, int start, int length)
    {
        var reader = new Utf8JsonReader(bytes.AsSpan(start, length), ReaderOptions);
        reader.Read();
        if (reader.TokenType is not JsonTokenType.StartObject)
        {
            throw new InvalidOperationException($"The value above '{_propertyName}' is not an object.");
        }

        (int Start, int Length)? value = null;
        _start = GetOffset(reader.TokenStartIndex);

        while (reader.Read() && reader.TokenType is JsonTokenType.PropertyName)
        {
            var nameStart = reader.TokenStartIndex;
            var isRequested = reader.ValueTextEquals(_propertyName);
            reader.Read();
            var valueStart = reader.TokenStartIndex;
            reader.Skip();

            var valueEnd = GetOffset(reader.BytesConsumed);
            if (isRequested)
            {
                _previousValueEnd = _lastValueEnd;
                _property = GetOffset(nameStart)..valueEnd;
                _value = GetOffset(valueStart)..valueEnd;
                value = (start + (int)valueStart, (int)(reader.BytesConsumed - valueStart));
            }

            _lastValueEnd = valueEnd;
        }

        _end = GetOffset(reader.TokenStartIndex);

        return value;

        int GetOffset(long index)
        {
            return Encoding.UTF8.GetCharCount(bytes.AsSpan(0, start + (int)index));
        }
    }

    private int? FindComma(int start, int end)
    {
        for (var index = start; index < end; index++)
        {
            switch (_text.AsSpan(index, end - index))
            {
                case [',', ..]:
                    return index;
                case ['/', '/', ..]:
                    index = _text.IndexOf('\n', index);
                    break;
                case ['/', '*', ..]:
                    index = _text.IndexOf("*/", index, StringComparison.Ordinal) + 1;
                    break;
            }
        }

        return null;
    }

    private string ReadIndent()
    {
        foreach (var line in _text.AsSpan().EnumerateLines())
        {
            var indentLength = line.Length - line.TrimStart(" \t").Length;
            if (indentLength > 0 && line[indentLength..] is ['"', ..])
            {
                return line[..indentLength].ToString();
            }
        }

        return new string(' ', DefaultIndentSize);
    }

    private string Format(JsonNode value, string indent)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, IndentCharacter = indent[0], IndentSize = indent.Length, NewLine = NewLine, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            value.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan).Replace("\n", $"\n{Repeat(indent, _depth)}", StringComparison.Ordinal);
    }

    private static string Repeat(string indent, int count)
    {
        return string.Concat(Enumerable.Repeat(indent, count));
    }
}
