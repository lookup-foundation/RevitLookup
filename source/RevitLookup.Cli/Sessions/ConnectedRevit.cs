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

using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Represents the connection of a command to a Revit and the document that the person selected.
/// </summary>
/// <param name="Client">The connection to the add-in.</param>
/// <param name="Session">The version and the capabilities of the Revit.</param>
/// <param name="DocumentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
/// <param name="Messages">The messages about the versions of Revit that returned no list of sessions.</param>
internal sealed record ConnectedRevit(AddinClient Client, InitializeResult Session, string? DocumentId, IReadOnlyList<string> Messages) : IDisposable
{
    /// <inheritdoc />
    public void Dispose()
    {
        Client.Dispose();
    }
}
