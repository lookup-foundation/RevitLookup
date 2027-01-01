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
///     Represents the files that contain the settings of the running Revit.
/// </summary>
/// <remarks>Each file can be missing.</remarks>
public sealed record RevitConfiguration
{
    /// <summary>
    ///     Gets or initializes the path of <c>Revit.ini</c> of the user.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the path of <c>Revit.ini</c> that Revit copies for a new user.
    /// </summary>
    public required string DefaultPath { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the journal that the running Revit writes.
    /// </summary>
    /// <remarks>The folder contains the journals of the previous starts.</remarks>
    public required string JournalPath { get; init; }
}
