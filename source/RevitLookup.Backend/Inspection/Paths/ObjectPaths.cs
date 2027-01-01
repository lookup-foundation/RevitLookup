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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Inspection.Paths;

/// <summary>
///     Represents the paths that select an object without another one.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="identifiers">The identifiers of the Revit API.</param>
/// <param name="entryPoints">The objects that the Revit API starts from.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ObjectPaths<TDocument>(IRevitObjects<TDocument> revitObjects, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, IRevitIdentifiers<TDocument> identifiers, IRevitEntryPoints entryPoints) where TDocument : class
{
    private const string DocumentStart = "Document";
    private const string ApplicationStart = "Application";
    private const string LinkStep = "GetLinkDocument()";

    /// <summary>
    ///     Finds the object that the first name of a path selects.
    /// </summary>
    /// <param name="name">The name of an entry point or of the document, an identifier of the API, for example <c>BuiltInCategory.OST_Walls</c>, or the ID or the unique ID of an element.</param>
    /// <param name="document">The document of the path.</param>
    /// <returns>The object, or <see langword="null" /> if the name selects none.</returns>
    /// <exception cref="ContractException">The document has no object for the identifier.</exception>
    public object? FindStart(string name, TDocument? document)
    {
        if (entryPoints.Find(name) is { } entryPoint)
        {
            return entryPoint;
        }

        if (name == DocumentStart)
        {
            return document;
        }

        return identifiers.FindObject(name, document) ?? (document is null ? null : FindElement(name, document));
    }

    /// <summary>
    ///     Returns the shortest path that selects an object in its document.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The name of the object, the ID of an element, or the path through the link of a linked document. <see langword="null" /> if only a member returns the object.</returns>
    public string? GetStart(object value)
    {
        if (value is TDocument document)
        {
            return FindLinkPath(document) ?? DocumentStart;
        }

        if (revitObjects.IsApplication(value))
        {
            return ApplicationStart;
        }

        if (elements.GetElementId(value) is not { } elementId)
        {
            return null;
        }

        return revitObjects.GetDocument(value) is { } elementDocument && FindLinkPath(elementDocument) is { } linkPath ? $"{linkPath}.{ValueText.Format(elementId)}" : ValueText.Format(elementId);
    }

    /// <summary>
    ///     Returns the document that the path of an object starts in.
    /// </summary>
    /// <param name="document">The document of the object.</param>
    /// <returns>The open document with the link for a linked document; otherwise, <paramref name="document" />.</returns>
    public TDocument GetHostDocument(TDocument document)
    {
        while (documents.FindLink(document) is { } link)
        {
            document = link.Host;
        }

        return document;
    }

    /// <summary>
    ///     Returns the text that is equal for all references to an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="document">The document of the path that selects the object.</param>
    /// <returns>The text, or <see langword="null" /> if the Revit API doesn't identify the object.</returns>
    /// <remarks>Two objects of the same type compare their texts.</remarks>
    public string? GetIdentity(object value, TDocument? document)
    {
        return value switch
        {
            TDocument openDocument => documents.GetDocumentId(openDocument),
            Type type => type.ToString(),
            _ when revitObjects.GetIdentifier(value) is { } identifier && (revitObjects.GetDocument(value) ?? document) is { } objectDocument => $"{documents.GetDocumentId(objectDocument)}/{ValueText.Format(identifier)}",
            _ => null
        };
    }

    private object? FindElement(string name, TDocument document)
    {
        return (ArgumentText.ParseId(name) ?? elements.FindElementId(document, name)) is { } elementId ? elements.FindElement(document, elementId) : null;
    }

    private string? FindLinkPath(TDocument document)
    {
        return documents.FindLink(document) is { } link ? $"{GetStart(link.Element)}.{LinkStep}" : null;
    }
}
