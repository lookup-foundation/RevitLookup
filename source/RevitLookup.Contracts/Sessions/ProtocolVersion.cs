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

namespace RevitLookup.Contracts.Sessions;

/// <summary>
///     Defines the version of the contracts and the rule for two different versions.
/// </summary>
public static class ProtocolVersion
{
    /// <summary>
    ///     The version of these contracts.
    /// </summary>
    /// <remarks>A minor version adds optional fields, kinds, and methods. Any other change requires the next major version.</remarks>
    public const string Current = "1.0";

    /// <summary>
    ///     Determines whether a process with another version understands these contracts.
    /// </summary>
    /// <param name="version">The version of the other process.</param>
    /// <returns><see langword="true" /> if the major versions are equal; otherwise, <see langword="false" />.</returns>
    /// <remarks>A text that isn't a version is incompatible.</remarks>
    [Pure]
    public static bool IsCompatible(string? version)
    {
        return Version.TryParse(version, out var remote) && remote.Major == Version.Parse(Current).Major;
    }
}
