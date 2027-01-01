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

using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Finds the documents of the emulated Revit.
/// </summary>
/// <param name="session">The session with the open documents.</param>
internal sealed class EmulatedDocuments(SampleSession session) : IRevitDocuments<Document>
{
    /// <inheritdoc />
    public event EventHandler? DocumentClosed
    {
        add => session.DocumentClosed += value;
        remove => session.DocumentClosed -= value;
    }

    /// <inheritdoc />
    public Document? ActiveDocument => session.ActiveDocument?.Object;

    /// <inheritdoc />
    public IReadOnlyList<Document> OpenDocuments => [..session.Documents.Select(static document => document.Object)];

    /// <inheritdoc />
    public Document? FindDocument(string documentId)
    {
        return session.FindDocument(documentId)?.Object;
    }

    /// <inheritdoc />
    public string GetDocumentId(Document document)
    {
        return document.m_proxy.Id;
    }

    /// <inheritdoc />
    public string GetDocumentName(Document document)
    {
        return document.m_proxy.Name;
    }

    /// <inheritdoc />
    public bool IsOpen(Document document)
    {
        return document.m_proxy.IsValid;
    }

    /// <inheritdoc />
    public DocumentLink<Document>? FindLink(Document document)
    {
        return document.m_proxy.Link is { } link ? new DocumentLink<Document>(link.Document.Object, link.Object) : null;
    }
}
