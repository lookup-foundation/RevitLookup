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

using RevitLookup.Sessions;

namespace RevitLookup.Inspection.Paths;

/// <summary>
///     Finds the elements that show the linked documents.
/// </summary>
/// <param name="session">The session with the open documents.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class DocumentLinks(RevitSession session)
{
    private readonly List<DocumentLink> _links = [];

    /// <summary>
    ///     Finds the element that shows a linked document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The link in the active document, or in another open one. <see langword="null" /> if the document isn't linked or no element shows it.</returns>
    public DocumentLink? Find(Document document)
    {
        if (!document.IsLinked)
        {
            return null;
        }

        _links.RemoveAll(static link => !link.Document.IsValidObject);

        if (_links.Find(link => link.Document.Equals(document)) is { } knownLink)
        {
            if (knownLink.IsCurrent)
            {
                return knownLink;
            }

            _links.Remove(knownLink);
        }

        var link = Search(document);
        if (link is not null)
        {
            _links.Add(link);
        }

        return link;
    }

    private DocumentLink? Search(Document document)
    {
        var activeDocument = RevitContext.ActiveDocument;
        var hosts = new Queue<Document>(session.GetOpenDocuments().OrderByDescending(openDocument => openDocument.Equals(activeDocument)));
        var linkedDocuments = new List<Document>();

        while (hosts.Count > 0)
        {
            var host = hosts.Dequeue();
            using var collector = new FilteredElementCollector(host);

            foreach (var link in collector.OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
            {
                // An unloaded link has no document
                if (link.GetLinkDocument() is not { } linkedDocument)
                {
                    continue;
                }

                if (linkedDocument.Equals(document))
                {
                    return new DocumentLink(document, host, link.Id);
                }

                // A linked document can contain further links
                if (!linkedDocuments.Exists(linkedDocument.Equals))
                {
                    linkedDocuments.Add(linkedDocument);
                    hosts.Enqueue(linkedDocument);
                }
            }
        }

        return null;
    }
}
