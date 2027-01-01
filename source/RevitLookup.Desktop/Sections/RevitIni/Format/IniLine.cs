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

namespace RevitLookup.Desktop.Sections.RevitIni.Format;

/// <summary>
///     Represents a line of a file with its line end.
/// </summary>
/// <param name="Text">The text without the line end.</param>
/// <param name="End">The line end, or an empty string for the last line.</param>
internal closed record IniLine(string Text, string End)
{
    /// <summary>
    ///     Parses a line.
    /// </summary>
    /// <param name="text">The text without the line end.</param>
    /// <param name="end">The line end.</param>
    /// <returns>A header, an entry, or a line of another kind.</returns>
    public static IniLine Parse(string text, string end)
    {
        var content = text.AsSpan().Trim();
        if (content is ['[', ..] && content.IndexOf(']') is > 0 and var headerEnd)
        {
            return new HeaderLine(text, end, content[1..headerEnd].Trim().ToString());
        }

        var name = content.TrimStart("; \t");
        if (name.IndexOf('=') is > 0 and var nameEnd)
        {
            return new EntryLine(text, end, name[..nameEnd].Trim().ToString(), name[(nameEnd + 1)..].Trim().ToString(), IsEnabled: content[0] != ';');
        }

        return new OtherLine(text, end);
    }
}

/// <summary>
///     Represents the header of a section.
/// </summary>
/// <param name="Text">The text without the line end.</param>
/// <param name="End">The line end.</param>
/// <param name="Section">The name of the section.</param>
internal sealed record HeaderLine(string Text, string End, string Section) : IniLine(Text, End);

/// <summary>
///     Represents an enabled or a disabled entry.
/// </summary>
/// <param name="Text">The text without the line end.</param>
/// <param name="End">The line end.</param>
/// <param name="Name">The name of the entry.</param>
/// <param name="Value">The value of the entry.</param>
/// <param name="IsEnabled">A value indicating whether the line has no semicolon at its start.</param>
internal sealed record EntryLine(string Text, string End, string Name, string Value, bool IsEnabled) : IniLine(Text, End)
{
    /// <summary>
    ///     Creates a line with another value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The line, whose text before the value is the same.</returns>
    public EntryLine WithValue(string value)
    {
        if (value == Value)
        {
            return this;
        }

        var afterName = Text[(Text.IndexOf('=') + 1)..];
        var valueStart = Text.Length - afterName.TrimStart().Length;

        return this with { Text = Text[..valueStart] + value, Value = value };
    }

    /// <summary>
    ///     Creates an enabled or a disabled line.
    /// </summary>
    /// <param name="isEnabled"><see langword="true" /> to remove the semicolon; otherwise, <see langword="false" />.</param>
    /// <returns>The line.</returns>
    public EntryLine WithIsEnabled(bool isEnabled)
    {
        if (isEnabled == IsEnabled)
        {
            return this;
        }

        return this with { Text = isEnabled ? Text.TrimStart(';', ' ', '\t') : $";{Text}", IsEnabled = isEnabled };
    }
}

/// <summary>
///     Represents an empty line, a comment, or a line of an unknown format.
/// </summary>
/// <param name="Text">The text without the line end.</param>
/// <param name="End">The line end.</param>
internal sealed record OtherLine(string Text, string End) : IniLine(Text, End);
