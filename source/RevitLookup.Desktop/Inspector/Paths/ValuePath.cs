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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Desktop.Inspector.Paths;

/// <summary>
///     Represents a path to a value, for example <c>850211.WallType.Parameters["Width"]</c>.
/// </summary>
internal sealed partial record ValuePath
{
    /// <summary>
    ///     The member of a link that returns its document.
    /// </summary>
    public const string LinkedDocumentStep = "GetLinkDocument";

    /// <summary>
    ///     The start of the paths in the active document.
    /// </summary>
    private const string DocumentStart = "Document";

    private ValuePath(string start, IReadOnlyList<string> steps)
    {
        Start = start;
        Steps = steps;
    }

    /// <summary>
    ///     Gets the path of the object that Revit finds without another one, for example the ID of an element.
    /// </summary>
    public string Start { get; }

    /// <summary>
    ///     Gets the members and the items after <see cref="Start" />, for example <c>WallType</c>, <c>Parameters["Width"]</c>, <c>[0]</c>, or the ID of an element after <see cref="LinkedDocumentStep" />.
    /// </summary>
    public IReadOnlyList<string> Steps { get; }

    /// <summary>
    ///     Gets a value indicating whether the path starts with a document or an element.
    /// </summary>
    public bool IsInDocument => Start is DocumentStart || IsElementId(Start);

    /// <summary>
    ///     Gets a value indicating whether the text can also be the name or the ID of a row, because it has neither members nor keys.
    /// </summary>
    public bool IsName => Steps.Count == 0 && !Start.EndsWith(']');

    /// <summary>
    ///     Parses a text that a person entered.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="path">When this method returns, contains the path if the text has its form.</param>
    /// <returns><see langword="true" /> if the text has the form of a path; otherwise, <see langword="false" />.</returns>
    /// <remarks>A name without a point also has this form, and only Revit knows whether an object has this path.</remarks>
    public static bool TryParse(string text, [NotNullWhen(true)] out ValuePath? path)
    {
        var match = PathPattern.Match(InspectionPath.Normalize(text));
        path = match.Success ? new ValuePath(match.Groups["start"].Value, match.Groups["step"].Captures.Select(capture => capture.Value).ToArray()) : null;

        return path is not null;
    }

    /// <summary>
    ///     Determines whether a step selects an item of a collection.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true" /> if the step is an index or a key; otherwise, <see langword="false" />.</returns>
    public static bool IsItem(string step)
    {
        return step.StartsWith('[');
    }

    /// <summary>
    ///     Determines whether a step selects an element of a linked document.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true" /> if the step is the ID of an element; otherwise, <see langword="false" />.</returns>
    public static bool IsElementId(string step)
    {
        return long.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    ///     Matches an object with its keys, then the members with optional parentheses and the items.
    /// </summary>
    [GeneratedRegex("""^(?<start>[^."\[\]()]+(?:\["(?:[^"\\]|\\.)*"\]|\[\d+\])*)(?:\.(?<step>Parameters\["(?:[^"\\]|\\.)*"\])|\.(?<step>[^."\[\]()]+)(?:\(\))?|(?<step>\["(?:[^"\\]|\\.)*"\]|\[\d+\]))*$""", RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant)]
    private static partial Regex PathPattern { get; }
}
