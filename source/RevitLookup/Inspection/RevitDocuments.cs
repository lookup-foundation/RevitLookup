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

using RevitLookup.Backend.Inspection;
using RevitLookup.Inspection.Paths;
using RevitLookup.Sessions;

namespace RevitLookup.Inspection;

/// <summary>
///     Represents the documents that are open in this Revit.
/// </summary>
/// <param name="session">The session with the identifiers of the documents.</param>
/// <param name="links">The finder of the elements that show the linked documents.</param>
internal sealed class RevitDocuments(RevitSession session, DocumentLinks links) : IRevitDocuments<Document>
{
    /// <inheritdoc />
    public event EventHandler? DocumentClosed
    {
        add => session.DocumentClosed += value;
        remove => session.DocumentClosed -= value;
    }

    /// <inheritdoc />
    public Document? ActiveDocument => RevitContext.ActiveDocument;

    /// <inheritdoc />
    public IReadOnlyList<Document> OpenDocuments => session.GetOpenDocuments();

    /// <inheritdoc />
    public Document? FindDocument(string documentId)
    {
        return session.FindDocument(documentId);
    }

    /// <inheritdoc />
    public string GetDocumentId(Document document)
    {
        return session.GetDocumentId(document);
    }

    /// <inheritdoc />
    public string GetDocumentName(Document document)
    {
        return RevitSession.GetName(document);
    }

    /// <inheritdoc />
    public bool IsOpen(Document document)
    {
        return document.IsValidObject;
    }

    /// <inheritdoc />
    public Document GetHostDocument(Document document)
    {
        while (links.Find(document) is { } link)
        {
            document = link.Host;
        }

        return document;
    }
}
