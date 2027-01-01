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

namespace RevitLookup.Cli.Output;

/// <summary>
///     Represents the differences between the output of the command line and the responses of the MCP server.
/// </summary>
internal sealed record ResponseStyle
{
    /// <summary>
    ///     Gets or initializes the name of the command that finds elements.
    /// </summary>
    public required string Find { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the command that reads an element.
    /// </summary>
    public required string Get { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the option that selects a session.
    /// </summary>
    public required string Session { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the option that limits the number of the results.
    /// </summary>
    public required string Limit { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the option that selects the fields.
    /// </summary>
    public required string Fields { get; init; }

    /// <summary>
    ///     Gets or initializes the action that lists the available fields.
    /// </summary>
    public required string ListFields { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the option that commits the changes of a script.
    /// </summary>
    public required string Commit { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether spaces align the columns of a table.
    /// </summary>
    /// <value>If the value is <see langword="false" />, a tab separates the columns.</value>
    public required bool HasAlignedColumns { get; init; }
}
