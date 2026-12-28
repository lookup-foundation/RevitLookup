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

namespace RevitLookup.Contracts.Scripts;

/// <summary>
///     Represents what the compilation of a script requires.
/// </summary>
public sealed record GetReferencesResult
{
    /// <summary>
    ///     Gets or initializes the target framework of the script, for example <c>net10.0-windows</c>.
    /// </summary>
    public required string TargetFramework { get; init; }

    /// <summary>
    ///     Gets or initializes the year in the name of the Revit version.
    /// </summary>
    public required string RevitVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the assemblies that the process shares with the script.
    /// </summary>
    public required IReadOnlyList<string> AssemblyPaths { get; init; }

    /// <summary>
    ///     Gets or initializes the C# source that declares <c>Dump</c>.
    /// </summary>
    public required string DumpSource { get; init; }
}
