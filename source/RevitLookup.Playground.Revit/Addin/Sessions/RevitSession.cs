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

using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Sessions;

/// <summary>
///     Finds the open documents.
/// </summary>
/// <param name="session">The state of the emulated Revit.</param>
internal sealed class RevitSession(SampleSession session)
{
    /// <summary>
    ///     Returns the open documents without the links.
    /// </summary>
    /// <returns>The documents in the order of their opening.</returns>
    public IReadOnlyList<Document> GetOpenDocuments()
    {
        return [.. session.Documents.Select(static document => document.Object)];
    }
}
