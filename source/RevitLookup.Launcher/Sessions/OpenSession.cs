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

using System.Text.Json;
using RevitLookup.Launcher.Versions;

namespace RevitLookup.Launcher.Sessions;

/// <summary>
///     Represents an open Revit.
/// </summary>
/// <param name="Version">The installed version that listed the Revit.</param>
/// <param name="Fields">The JSON object with the fields.</param>
internal sealed record OpenSession(InstalledVersion Version, JsonElement Fields)
{
    /// <summary>
    ///     Gets the names of the fields.
    /// </summary>
    public static IReadOnlyList<string> FieldNames { get; } = ["id", "revitVersion", "documents"];

    /// <summary>
    ///     Gets the identifier of the Revit process.
    /// </summary>
    public string Id => Fields.GetProperty("id").GetRawText();

    /// <summary>
    ///     Gets the year of Revit.
    /// </summary>
    public string RevitVersion => Fields.GetProperty("revitVersion").GetString()!;

    /// <summary>
    ///     Gets the titles of the open documents.
    /// </summary>
    public IEnumerable<string> Documents => Fields.GetProperty("documents").EnumerateArray().Select(static document => document.GetString()!);
}
