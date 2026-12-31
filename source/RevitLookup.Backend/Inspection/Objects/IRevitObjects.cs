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
///     Defines a contract that reads the document, the number, the state, and the texts of an object of Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitObjects<TDocument> where TDocument : class
{
    /// <summary>
    ///     Checks whether an object represents the running Revit without its user interface.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true" /> if the object represents the running Revit; otherwise, <see langword="false" />.</returns>
    bool IsApplication(object value);

    /// <summary>
    ///     Returns the number that identifies an object in its document.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The ID of an element or of a category, or the number of an ID. <see langword="null" /> if the Revit API doesn't number the object.</returns>
    long? GetIdentifier(object value);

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
