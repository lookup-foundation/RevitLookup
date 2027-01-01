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

namespace RevitLookup.Cli.Model;

/// <summary>
///     Represents the result of a command.
/// </summary>
/// <param name="Text">The table, the value, or the JSON. Each line ends with a line break.</param>
/// <param name="Messages">The messages about the result.</param>
internal sealed record ModelResponse(string Text, IReadOnlyList<string> Messages)
{
    /// <summary>
    ///     Gets or initializes the number of characters that <see cref="Text" /> doesn't contain.
    /// </summary>
    /// <value>Defaults to 0. Only the output of a script has a limit.</value>
    public long TruncatedLength { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether a script ended with an exit code that isn't 0.
    /// </summary>
    public bool IsFailed { get; init; }
}
