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

namespace RevitLookup.Contracts.Background;

/// <summary>
///     Represents a request of a client for a connection to one Revit.
/// </summary>
public sealed record ConnectSessionRequest
{
    /// <summary>
    ///     Gets or initializes the identifier of the Revit process.
    /// </summary>
    public required int ProcessId { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the pipe on which the client waits for the add-in.
    /// </summary>
    public required string PipeName { get; init; }
}
