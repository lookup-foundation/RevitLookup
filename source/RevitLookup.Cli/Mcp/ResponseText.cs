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

using RevitLookup.Cli.Model;

namespace RevitLookup.Cli.Mcp;

/// <summary>
///     Creates the texts of a response and cuts a long one.
/// </summary>
internal static class ResponseText
{
    /// <summary>
    ///     The maximum number of tokens in the data of a response.
    /// </summary>
    /// <remarks><see href="https://code.claude.com/docs/en/mcp#mcp-output-limits-and-warnings">Claude Code</see> shows a warning for a longer response.</remarks>
    public const int MaxTokenCount = 10_000;

    /// <summary>
    ///     The number of characters in a token.
    /// </summary>
    /// <remarks>
    ///     The value is the lowest ratio of the responses in English and Russian, measured with Claude Opus 5.6: 1.8 for a table of elements, 1.9 for a table of members, and 2.0 for JSON.
    ///     The ratio of an average text is <see href="https://platform.claude.com/docs/en/about-claude/models/overview">2.5</see>.
    /// </remarks>
    private const double CharactersPerToken = 1.8;

    /// <summary>
    ///     The maximum number of characters in the data of a response.
    /// </summary>
    public const int MaxLength = (int)(MaxTokenCount * CharactersPerToken);

    /// <summary>
    ///     Creates the texts of a response.
    /// </summary>
    /// <param name="response">The result of the command.</param>
    /// <param name="continuationHint">The sentence that says how to read the rest of a cut response.</param>
    /// <returns>The data and the messages. A line of the data ends with a line feed.</returns>
    public static IEnumerable<string> Create(ModelResponse response, string continuationHint)
    {
        var text = response.Text.ReplaceLineEndings("\n").TrimEnd('\n');
        var data = Cut(text);
        if (data.Length > 0)
        {
            yield return data;
        }

        var length = text.Length + response.TruncatedLength;
        if (data.Length < length)
        {
            yield return $"The response is cut. Showing {data.Length:N0} of {length:N0} characters, about {CountTokens(data.Length):N0} of {CountTokens(length):N0} tokens. {continuationHint}";
        }

        if (response.Messages.Count > 0)
        {
            yield return string.Join('\n', response.Messages);
        }
    }

    /// <summary>
    ///     Estimates the number of tokens in a text.
    /// </summary>
    /// <param name="length">The number of characters.</param>
    /// <returns>The number of tokens.</returns>
    public static long CountTokens(long length)
    {
        return (long)Math.Ceiling(length / CharactersPerToken);
    }

    private static string Cut(string text)
    {
        if (text.Length <= MaxLength)
        {
            return text;
        }

        var lineEnd = text.LastIndexOf('\n', MaxLength);

        return text[..(lineEnd > 0 ? lineEnd : MaxLength)];
    }
}
