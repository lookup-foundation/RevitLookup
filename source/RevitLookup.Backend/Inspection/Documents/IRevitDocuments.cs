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

namespace RevitLookup.Backend.Inspection.Documents;

/// <summary>
///     Defines a contract that finds the documents of Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitDocuments<TDocument> where TDocument : class
{
    /// <summary>
    ///     An event that is raised after a document closed.
    /// </summary>
    event EventHandler? DocumentClosed;

    /// <summary>
    ///     Gets the active document, or <see langword="null" /> if no document is open.
    /// </summary>
    TDocument? ActiveDocument { get; }

    /// <summary>
    ///     Gets the open documents without the linked ones.
    /// </summary>
    IReadOnlyList<TDocument> OpenDocuments { get; }

    /// <summary>
    ///     Finds an open document.
    /// </summary>
    /// <param name="documentId">The identifier of the document.</param>
    /// <returns>The document, or <see langword="null" /> if no open document has the identifier.</returns>
    TDocument? FindDocument(string documentId);

    /// <summary>
    ///     Returns the identifier of a document.
    /// </summary>
    /// <param name="document">The open document, or a document that another one links.</param>
    /// <returns>The identifier of the document.</returns>
    string GetDocumentId(TDocument document);

    /// <summary>
    ///     Returns the name of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The name of the file, or the title of a document without a file.</returns>
    string GetDocumentName(TDocument document);

    /// <summary>
    ///     Checks whether a document is open.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns><see langword="true" /> if the document is open; otherwise, <see langword="false" />.</returns>
    bool IsOpen(TDocument document);

    /// <summary>
    ///     Finds the element that shows a linked document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The link in the active document, or in another open one. <see langword="null" /> if the document isn't linked or no element shows it.</returns>
    DocumentLink<TDocument>? FindLink(TDocument document);
}
