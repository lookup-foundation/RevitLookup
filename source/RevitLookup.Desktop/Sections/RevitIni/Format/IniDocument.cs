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

using System.Collections.Immutable;
using System.Text;

namespace RevitLookup.Desktop.Sections.RevitIni.Format;

/// <summary>
///     Represents the content of <c>Revit.ini</c>.
/// </summary>
/// <remarks>A change creates a new document. The other lines, their line ends, and the encoding are the same.</remarks>
internal sealed class IniDocument
{
    private const string WindowsLineEnd = "\r\n";

    private readonly Encoding _encoding;
    private readonly ImmutableList<IniLine> _lines;

    private IniDocument(ImmutableList<IniLine> lines, Encoding encoding)
    {
        _lines = lines;
        _encoding = encoding;
        Entries = FindLines()
            .GroupBy(static line => line.Key)
            .ToDictionary(static lines => lines.Key, static lines => CreateEntry(lines.Key, FindUsedLine(lines).Line));
    }

    /// <summary>
    ///     Gets a document without lines.
    /// </summary>
    public static IniDocument Empty { get; } = new([], Encoding.Unicode);

    /// <summary>
    ///     Gets the name of the encoding.
    /// </summary>
    public string EncodingName => _encoding.WebName;

    /// <summary>
    ///     Gets the entries by their section and name.
    /// </summary>
    /// <remarks>If several lines have the same section and name, the entry has the value of the line that Windows reads: the first enabled one.</remarks>
    public IReadOnlyDictionary<EntryKey, IniEntry> Entries { get; }

    /// <summary>
    ///     Reads a document from the bytes of a file.
    /// </summary>
    /// <param name="content">The bytes.</param>
    /// <returns>The document.</returns>
    /// <exception cref="DecoderFallbackException">The bytes don't match the encoding of the file.</exception>
    public static IniDocument Decode(ReadOnlySpan<byte> content)
    {
        var encoding = FindEncoding(content);
        var text = encoding.GetString(content[encoding.Preamble.Length..]);

        return new IniDocument([..ParseLines(text)], encoding);
    }

    /// <summary>
    ///     Writes the document as the bytes of a file.
    /// </summary>
    /// <returns>The bytes in the encoding of the source file.</returns>
    /// <exception cref="EncoderFallbackException">The encoding doesn't support a character.</exception>
    public byte[] Encode()
    {
        return [.._encoding.Preamble, .._encoding.GetBytes(ToString())];
    }

    /// <summary>
    ///     Adds or changes an entry.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The changed document.</returns>
    /// <remarks>A new entry is the last one of its section. A disabled entry disables every line with its section and name.</remarks>
    public IniDocument Set(IniEntry entry)
    {
        var matches = FindLines()
            .Where(line => line.Key == entry.Key)
            .ToArray();

        if (matches is [])
        {
            return Create(Insert(entry));
        }

        var usedIndex = FindUsedLine(matches).Index;
        var lines = _lines.ToBuilder();
        foreach (var (index, _, line) in matches)
        {
            if (index == usedIndex)
            {
                lines[index] = line.WithValue(entry.Value).WithIsEnabled(entry.IsEnabled);
            }
            else if (!entry.IsEnabled)
            {
                lines[index] = line.WithIsEnabled(false);
            }
        }

        return Create(lines.ToImmutable());
    }

    /// <summary>
    ///     Removes every line of an entry.
    /// </summary>
    /// <param name="key">The section and the name.</param>
    /// <returns>The changed document.</returns>
    public IniDocument Remove(EntryKey key)
    {
        var indexes = FindLines()
            .Where(line => line.Key == key)
            .Select(static line => line.Index)
            .ToHashSet();

        return Create([.._lines.Where((_, index) => !indexes.Contains(index))]);
    }

    /// <summary>
    ///     Checks whether another document has the same text and encoding.
    /// </summary>
    /// <param name="other">The document.</param>
    /// <returns><see langword="true" /> if a file with either document has the same bytes; otherwise, <see langword="false" />.</returns>
    public bool HasSameContent(IniDocument other)
    {
        return _encoding.Equals(other._encoding) && _lines.SequenceEqual(other._lines);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return string.Concat(_lines.Select(static line => line.Text + line.End));
    }

    private IniDocument Create(ImmutableList<IniLine> lines)
    {
        return new IniDocument(lines, _encoding);
    }

    private ImmutableList<IniLine> Insert(IniEntry entry)
    {
        var (section, name) = entry.Key;
        var line = new EntryLine($"{name}={entry.Value}", End: string.Empty, name, entry.Value, IsEnabled: true).WithIsEnabled(entry.IsEnabled);
        if (section is "")
        {
            return InsertAfter(_lines, index: -1, line);
        }

        var header = _lines.FindIndex(existingLine => existingLine is HeaderLine header && header.Section.Equals(section, StringComparison.OrdinalIgnoreCase));

        if (header < 0)
        {
            var lines = InsertAfter(_lines, _lines.Count - 1, new HeaderLine($"[{section}]", End: string.Empty, section));

            return InsertAfter(lines, lines.Count - 1, line);
        }

        var nextHeader = _lines.FindIndex(header + 1, static line => line is HeaderLine);
        var last = _lines.FindLastIndex(nextHeader < 0 ? _lines.Count - 1 : nextHeader - 1, static line => !string.IsNullOrWhiteSpace(line.Text));

        return InsertAfter(_lines, last, line);
    }

    private ImmutableList<IniLine> InsertAfter(ImmutableList<IniLine> lines, int index, IniLine line)
    {
        var lineEnd = _lines.IsEmpty || _lines[0].End is "" ? WindowsLineEnd : _lines[0].End;
        if (index < 0)
        {
            return lines.Insert(0, line with { End = lineEnd });
        }

        var previousLine = lines[index];

        return lines
            .SetItem(index, previousLine.End is "" ? previousLine with { End = lineEnd } : previousLine)
            .Insert(index + 1, line with { End = previousLine.End });
    }

    private IEnumerable<(int Index, EntryKey Key, EntryLine Line)> FindLines()
    {
        var section = string.Empty;
        for (var index = 0; index < _lines.Count; index++)
        {
            switch (_lines[index])
            {
                case HeaderLine header:
                    section = header.Section;
                    break;
                case EntryLine line:
                    yield return (index, new EntryKey(section, line.Name), line);
                    break;
            }
        }
    }

    private static (int Index, EntryKey Key, EntryLine Line) FindUsedLine(IEnumerable<(int Index, EntryKey Key, EntryLine Line)> lines)
    {
        return lines.OrderByDescending(static line => line.Line.IsEnabled).First();
    }

    private static IniEntry CreateEntry(EntryKey key, EntryLine line)
    {
        return new IniEntry(key, line.Value, line.IsEnabled);
    }

    private static IEnumerable<IniLine> ParseLines(string text)
    {
        var start = 0;
        while (start < text.Length)
        {
            var length = text.AsSpan(start).IndexOfAny('\r', '\n');
            if (length < 0)
            {
                yield return IniLine.Parse(text[start..], end: string.Empty);
                yield break;
            }

            var end = start + length;
            var next = text.AsSpan(end).StartsWith(WindowsLineEnd) ? end + 2 : end + 1;

            yield return IniLine.Parse(text[start..end], text[end..next]);
            start = next;
        }
    }

    private static Encoding FindEncoding(ReadOnlySpan<byte> content)
    {
        return content switch
        {
            [0xFF, 0xFE, ..] => new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
            [0xFE, 0xFF, ..] => new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true),
            [0xEF, 0xBB, 0xBF, ..] => new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true),
            [_, 0, ..] => new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true),
            _ => SystemEncoding.Create()
        };
    }
}
