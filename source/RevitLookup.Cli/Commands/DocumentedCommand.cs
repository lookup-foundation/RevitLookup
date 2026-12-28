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

using System.CommandLine;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents a command whose help contains examples.
/// </summary>
/// <param name="name">The name of the command.</param>
/// <param name="description">The result of the command in one line.</param>
internal abstract class DocumentedCommand(string name, string description) : Command(name, description)
{
    /// <summary>
    ///     Gets the arguments in the usage line, or <see langword="null" /> if the line lists the declared arguments.
    /// </summary>
    public virtual string? Usage => null;

    /// <summary>
    ///     Gets the examples of the command.
    /// </summary>
    public abstract IReadOnlyList<string> Examples { get; }
}
