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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Defines a contract that finds the elements of the open documents and reads their properties.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitElements<TDocument> where TDocument : class
{
    /// <summary>
    ///     An event that is raised after a change of a document.
    /// </summary>
    /// <remarks>The Revit thread raises the event.</remarks>
    event EventHandler<DocumentChange<TDocument>>? DocumentChanged;

    /// <summary>
    ///     Finds an element.
    /// </summary>
    /// <param name="document">The document of the element.</param>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The element, or <see langword="null" /> if the document doesn't contain it.</returns>
    object? FindElement(TDocument document, long elementId);

    /// <summary>
    ///     Returns the ID of an element.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The ID, or <see langword="null" /> if the object isn't an element of a document.</returns>
    long? GetElementId(object value);

    /// <summary>
    ///     Returns the name of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The title of a view, for example <c>Floor Plan: Level 1</c>, or the name of another element. The name can be empty.</returns>
    string GetElementName(object element);

    /// <summary>
    ///     Returns the active view of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The view, or <see langword="null" /> if the document has no active view.</returns>
    object? GetActiveView(TDocument document);

    /// <summary>
    ///     Checks whether Revit can list the elements that a view shows.
    /// </summary>
    /// <param name="document">The document of the view.</param>
    /// <param name="viewId">The ID of the view.</param>
    /// <returns><see langword="true" /> if the view shows elements; otherwise, <see langword="false" />.</returns>
    bool HasVisibleElements(TDocument document, long viewId);

    /// <summary>
    ///     Lists the elements that a view shows.
    /// </summary>
    /// <param name="document">The document of the view.</param>
    /// <param name="viewId">The ID of the view.</param>
    /// <returns>The IDs of the elements.</returns>
    IReadOnlyCollection<long> GetVisibleElementIds(TDocument document, long viewId);

    /// <summary>
    ///     Lists the elements of a document with their types.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The IDs of the elements.</returns>
    IReadOnlyCollection<long> GetElementIds(TDocument document);

    /// <summary>
    ///     Lists the elements without their types that can have a category and a class.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="category">The name of the category, or <see langword="null" /> for any category.</param>
    /// <param name="className">The short or the full name of the class, or <see langword="null" /> for any class.</param>
    /// <returns>The IDs of the elements. Some of them can have another category or another class.</returns>
    IReadOnlyCollection<long> GetElementIds(TDocument document, string? category, string? className);

    /// <summary>
    ///     Finds an element by its unique ID.
    /// </summary>
    /// <param name="document">The document of the element.</param>
    /// <param name="uniqueId">The unique ID.</param>
    /// <returns>The ID of the element, or <see langword="null" /> if the document doesn't contain it.</returns>
    long? FindElementId(TDocument document, string uniqueId);

    /// <summary>
    ///     Reads the properties that group an element.
    /// </summary>
    /// <param name="document">The document of the element.</param>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The properties, or <see langword="null" /> if the document doesn't contain the element.</returns>
    ElementProperties? ReadProperties(TDocument document, long elementId);

    /// <summary>
    ///     Returns the name of a category.
    /// </summary>
    /// <param name="document">The document of the category.</param>
    /// <param name="categoryId">The ID of the category.</param>
    /// <returns>The name, or <see langword="null" /> if Revit has no category with the ID.</returns>
    string? GetCategoryName(TDocument document, long categoryId);

    /// <summary>
    ///     Finds the name of a category.
    /// </summary>
    /// <param name="document">The document of the category.</param>
    /// <param name="builtInCategory">The name in <c>BuiltInCategory</c>.</param>
    /// <returns>The name in the language of Revit, or <see langword="null" /> if the document has no such category.</returns>
    string? FindCategoryName(TDocument document, string builtInCategory);

    /// <summary>
    ///     Returns the elevation of a level.
    /// </summary>
    /// <param name="level">The element of the level.</param>
    /// <returns>The elevation in feet.</returns>
    double GetElevation(object level);

    /// <summary>
    ///     Returns the mark of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The mark, or <see langword="null" /> if the element has none.</returns>
    string? GetMark(object element);

    /// <summary>
    ///     Returns the IFC GUID of an element or a type.
    /// </summary>
    /// <param name="element">The element or the type.</param>
    /// <returns>The IFC GUID, or <see langword="null" /> if the element has none.</returns>
    string? GetIfcGuid(object element);

    /// <summary>
    ///     Creates a function that reads a parameter of an element.
    /// </summary>
    /// <param name="name">The name of the parameter, its name in <c>BuiltInParameter</c>, or the GUID of a shared parameter.</param>
    /// <returns>The function. It returns <see langword="null" /> if the element has no such parameter.</returns>
    Func<object, ProjectValue?> CreateParameterReader(string name);

    /// <summary>
    ///     Creates a function that checks whether an element has a parameter.
    /// </summary>
    /// <param name="name">The name of the parameter, its name in <c>BuiltInParameter</c>, or the GUID of a shared parameter.</param>
    /// <returns>The function. It returns <see langword="true" /> for a parameter without a value too.</returns>
    Func<object, bool> CreateParameterCheck(string name);

    /// <summary>
    ///     Checks whether Revit can delete an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true" /> if Revit can delete the element from its document; otherwise, <see langword="false" />.</returns>
    bool CanDelete(object element);

    /// <summary>
    ///     Deletes elements in the open transaction.
    /// </summary>
    /// <param name="document">The document with the elements.</param>
    /// <param name="elementIds">The IDs of the elements.</param>
    /// <returns>The number of the deleted elements, which includes the elements that depend on the selected ones.</returns>
    int DeleteElements(TDocument document, IReadOnlyCollection<long> elementIds);
}
