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
///     Represents a run of a compiled script.
/// </summary>
public sealed record RunScriptRequest
{
    /// <summary>
    ///     Gets or initializes the path of the compiled assembly.
    /// </summary>
    /// <remarks>The folder contains the assemblies of the packages. The add-in reads the managed assemblies into memory and doesn't lock their files.</remarks>
    public required string AssemblyPath { get; init; }

    /// <summary>
    ///     Gets or initializes the arguments of the script.
    /// </summary>
    public required IReadOnlyList<string> Arguments { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the document that the add-in activates before the run.
    /// </summary>
    /// <value>Defaults to <see langword="null" />, which selects the active document.</value>
    public string? DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the model has the changes of the script after a successful run.
    /// </summary>
    /// <value>If the value is <see langword="false" />, Revit undoes the changes.</value>
    public required bool ShouldCommit { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of the items and the members that <c>Dump</c> prints.
    /// </summary>
    /// <remarks>The limit doesn't apply to the members that the script selects.</remarks>
    public required int MaxItemCount { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of characters in a text that <c>Dump</c> prints.
    /// </summary>
    /// <remarks>The limit doesn't apply to the members that the script selects.</remarks>
    public required int MaxTextLength { get; init; }
}
