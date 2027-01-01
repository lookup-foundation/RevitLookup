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

using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Model;

/// <summary>
///     Represents a script that a command runs in Revit.
/// </summary>
internal sealed record ScriptCall
{
    /// <summary>
    ///     Gets or initializes the Revit and the document.
    /// </summary>
    public required ModelSelection Selection { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the file with the C# code.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the arguments of the script.
    /// </summary>
    public required IReadOnlyList<string> Arguments { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the model has the changes of the script after a successful run.
    /// </summary>
    public required bool ShouldCommit { get; init; }
}
