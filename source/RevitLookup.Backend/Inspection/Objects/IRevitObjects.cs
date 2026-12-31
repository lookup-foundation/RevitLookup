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

using LookupEngine.Abstractions.Decomposition;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Defines a contract that finds the objects of Revit and identifies them.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitObjects<TDocument> where TDocument : class
{
    /// <summary>
    ///     Finds the object that the first name of a path selects.
    /// </summary>
    /// <param name="name">The ID or the unique ID of an element, the name of an object of the session, or an identifier of the API, for example <c>BuiltInCategory.OST_Walls</c>.</param>
    /// <param name="document">The document of the path.</param>
    /// <returns>The object, or <see langword="null" /> if the name selects none.</returns>
    /// <exception cref="Contracts.Errors.ContractException">The document has no object for the identifier.</exception>
    object? FindPathStart(string name, TDocument? document);

    /// <summary>
    ///     Returns the shortest path that selects an object in its document.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The name of the object, the ID of an element, or the path through the link of a linked document. <see langword="null" /> if only a member returns the object.</returns>
    string? GetPathStart(object value);

    /// <summary>
    ///     Returns the collection that a path selects the items of an object from.
    /// </summary>
    /// <param name="value">The object before the square brackets of a path.</param>
    /// <returns>The collection with the parts of the object, or the object itself.</returns>
    object GetItemSource(object value);

    /// <summary>
    ///     Returns the document of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The document, or <see langword="null" /> if the object has none.</returns>
    TDocument? GetDocument(object value);

    /// <summary>
    ///     Finds the document of an event.
    /// </summary>
    /// <param name="eventArgs">The arguments of the event.</param>
    /// <returns>The document, or <see langword="null" /> if the arguments contain none.</returns>
    /// <remarks>The method reads a member of the arguments. The handler of the event doesn't call it.</remarks>
    TDocument? FindEventDocument(EventArgs eventArgs);

    /// <summary>
    ///     Returns the text that is equal for all references to an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The text, or <see langword="null" /> if the Revit API doesn't identify the object.</returns>
    /// <remarks>Two objects of the same type compare their texts.</remarks>
    string? GetIdentity(object value, TDocument? document);

    /// <summary>
    ///     Checks whether an object exists in Revit.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns><see langword="false" /> if Revit deleted the object; otherwise, <see langword="true" />.</returns>
    bool IsValid(object value);

    /// <summary>
    ///     Returns the text that distinguishes an object from its neighbors in a tree.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <returns>The text, or <see langword="null" /> if the descriptor defines none.</returns>
    string? GetRowText(Descriptor? descriptor);

    /// <summary>
    ///     Returns the explanation of an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <returns>The text, or <see langword="null" /> if the descriptor defines none.</returns>
    string? GetSummary(Descriptor? descriptor);
}
