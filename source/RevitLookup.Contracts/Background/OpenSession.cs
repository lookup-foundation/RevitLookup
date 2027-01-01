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

using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Contracts.Background;

/// <summary>
///     Represents an open Revit in the registry of the background process.
/// </summary>
public sealed record OpenSession
{
    /// <summary>
    ///     Gets or initializes the identifier of the Revit process.
    /// </summary>
    public required int ProcessId { get; init; }

    /// <summary>
    ///     Gets or initializes the year in the name of the Revit version.
    /// </summary>
    public required string RevitVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the open documents.
    /// </summary>
    public required IReadOnlyList<OpenDocument> Documents { get; init; }
}
