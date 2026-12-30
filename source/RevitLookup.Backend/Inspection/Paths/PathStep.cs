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

using LookupEngine;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.Paths;

/// <summary>
///     Represents one step of a <see cref="MemberPath" />.
/// </summary>
internal closed record PathStep
{
    /// <summary>
    ///     Converts a text to the steps of a path.
    /// </summary>
    /// <param name="text">The text of the path.</param>
    /// <returns>The steps in the order of the path.</returns>
    /// <exception cref="ContractException"><paramref name="text" /> isn't a path.</exception>
    public static IReadOnlyList<PathStep> Parse(string text)
    {
        if (!MemberPath.TryParse(text, out var path))
        {
            throw new ContractException(new NotFoundError { MissingPart = text });
        }

        var fullText = path.ToString();
        var steps = new List<PathStep>();
        var position = 0;

        while (position < fullText.Length)
        {
            var isItem = fullText[position] == '[';
            var end = isItem ? FindItemEnd(fullText, position) : FindMemberEnd(fullText, position);
            var step = fullText[position..end];
            steps.Add(isItem ? new ItemStep(step) : new MemberStep(step.EndsWith("()", StringComparison.Ordinal) ? step[..^2] : step));
            position = end < fullText.Length && fullText[end] == '.' ? end + 1 : end;
        }

        return steps;
    }

    /// <summary>
    ///     Finds the key of the parameter that a path selects.
    /// </summary>
    /// <param name="path">The steps of the path.</param>
    /// <returns>The key, or <see langword="null" /> for a path to another member.</returns>
    public static string? FindParameterKey(IReadOnlyList<PathStep> path)
    {
        return path.Count > 1 && path[^2] is MemberStep { Name: "Parameters" } && path[^1] is ItemStep item ? item.Key : null;
    }

    private static int FindMemberEnd(string text, int start)
    {
        var end = text.IndexOfAny(['.', '['], start);

        return end < 0 ? text.Length : end;
    }

    private static int FindItemEnd(string text, int start)
    {
        if (text[start + 1] != '"')
        {
            return text.IndexOf(']', start) + 1;
        }

        var position = start + 2;
        while (text[position] != '"')
        {
            position += text[position] == '\\' ? 2 : 1;
        }

        return position + 2;
    }
}

/// <summary>
///     Represents a step to a member of an object.
/// </summary>
/// <param name="Name">The name of the member.</param>
internal sealed record MemberStep(string Name) : PathStep
{
    /// <inheritdoc />
    public override string ToString()
    {
        return Name;
    }
}

/// <summary>
///     Represents a step to an item of a collection.
/// </summary>
/// <param name="Text">The index or the key in square brackets, for example <c>[0]</c>.</param>
internal sealed record ItemStep(string Text) : PathStep
{
    /// <summary>
    ///     Gets the key without quotation marks and backslashes before its characters, or <see langword="null" /> if the step contains an index.
    /// </summary>
    public string? Key => Text[1] == '"' ? InspectionPath.ParseKey(Text[1..^1]) : null;

    /// <summary>
    ///     Checks whether the step selects a result by its description.
    /// </summary>
    /// <param name="description">The description of the result.</param>
    /// <returns><see langword="true" /> if the key is the description; otherwise, <see langword="false" />.</returns>
    public bool IsKey(string? description)
    {
        return description is not null && Text == FormatKey(description);
    }

    /// <summary>
    ///     Checks whether the step selects an item by its position.
    /// </summary>
    /// <param name="index">The position of the item in the collection.</param>
    /// <returns><see langword="true" /> if the step contains the position; otherwise, <see langword="false" />.</returns>
    public bool IsIndex(int index)
    {
        return Text == $"[{ValueText.Format(index)}]";
    }

    /// <summary>
    ///     Returns the text of the step that selects an item by its key.
    /// </summary>
    /// <param name="key">The key of the item.</param>
    /// <returns>The key in quotation marks and square brackets.</returns>
    public static string FormatKey(string key)
    {
        return $"[\"{key.Replace("\\", @"\\").Replace("\"", "\\\"")}\"]";
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Text;
    }
}
