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
    ///     Occurs after a document closes.
    /// </summary>
    public event EventHandler? DocumentClosed
    {
        add => session.DocumentClosed += value;
        remove => session.DocumentClosed -= value;
    }

    /// <summary>
    ///     Returns the name of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The name of the file, or the title of a document without a file.</returns>
    public static string GetName(Document document)
    {
        return document.m_proxy.Name;
    }

    /// <summary>
    ///     Returns the open documents without the links.
    /// </summary>
    /// <returns>The documents in the order of their opening.</returns>
    public IReadOnlyList<Document> GetOpenDocuments()
    {
        return [.. session.Documents.Select(static document => document.Object)];
    }

    /// <summary>
    ///     Finds an open document or a linked document.
    /// </summary>
    /// <param name="documentId">The identifier of the document.</param>
    /// <returns>The document, or <see langword="null" /> if it is closed.</returns>
    public Document? FindDocument(string documentId)
    {
        return session.FindDocument(documentId)?.Object;
    }

    /// <summary>
    ///     Returns the identifier of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The identifier, for example <c>d:1</c>.</returns>
    public string GetDocumentId(Document document)
    {
        return document.m_proxy.Id;
    }
}
