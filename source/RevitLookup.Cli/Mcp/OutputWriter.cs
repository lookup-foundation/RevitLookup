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

using System.Text;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Stores the start of the output of a script and counts the remaining characters.
/// </summary>
/// <remarks>A script can print more text than the memory of the computer contains.</remarks>
internal sealed class OutputWriter : TextWriter
{
    /// <summary>
    ///     The maximum number of the stored characters.
    /// </summary>
    /// <remarks>The response replaces a line break of two characters with one character, therefore the value is twice the length of the response.</remarks>
    private const int MaxLength = 2 * ResponseText.MaxLength;

    private readonly StringBuilder _text = new();

    /// <summary>
    ///     Gets the number of characters that the writer didn't store.
    /// </summary>
    public long TruncatedLength { get; private set; }

    /// <inheritdoc />
    public override Encoding Encoding => Encoding.UTF8;

    /// <inheritdoc />
    public override void Write(char value)
    {
        Write([value]);
    }

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count)
    {
        Write(buffer.AsSpan(index, count));
    }

    /// <inheritdoc />
    public override void Write(string? value)
    {
        Write(value.AsSpan());
    }

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<char> buffer)
    {
        var length = Math.Min(buffer.Length, MaxLength - _text.Length);
        _text.Append(buffer[..length]);
        TruncatedLength += buffer.Length - length;
    }

    /// <summary>
    ///     Returns the stored text.
    /// </summary>
    /// <returns>The start of the output.</returns>
    public override string ToString()
    {
        return _text.ToString();
    }
}
