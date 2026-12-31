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

namespace RevitLookup.Contracts.Modules;

/// <summary>
///     Represents an assembly of the Revit process.
/// </summary>
public sealed record LoadedModule
{
    /// <summary>
    ///     Gets or initializes the name of the assembly.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the version of the assembly.
    /// </summary>
    public required string Version { get; init; }

    /// <summary>
    ///     Gets or initializes the name with the version, the culture, and the public key token.
    /// </summary>
    public required string FullName { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the load context, or of the application domain in .NET Framework.
    /// </summary>
    public required string LoadContext { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the file, or <see langword="null" /> if the process loaded the assembly from memory.
    /// </summary>
    public string? Path { get; init; }
}
