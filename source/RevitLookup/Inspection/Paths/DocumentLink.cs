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

namespace RevitLookup.Inspection.Paths;

/// <summary>
///     Represents the element that shows a linked document in another one.
/// </summary>
/// <param name="Document">The linked document.</param>
/// <param name="Host">The document with the element.</param>
/// <param name="LinkId">The ID of the <see cref="RevitLinkInstance" />.</param>
internal sealed record DocumentLink(Document Document, Document Host, ElementId LinkId)
{
    /// <summary>
    ///     Gets a value indicating whether the element shows the document at this moment.
    /// </summary>
    /// <remarks>The person can delete the link, unload it, or load another file.</remarks>
    public bool IsCurrent => Document.IsValidObject && Host.IsValidObject && Host.GetElement(LinkId) is RevitLinkInstance link && link.GetLinkDocument() is { } document && document.Equals(Document);
}
