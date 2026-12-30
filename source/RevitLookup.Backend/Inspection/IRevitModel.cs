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

using System.Reflection;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection;

/// <summary>
///     Defines a contract that finds the objects of Revit and converts the values of its API.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitModel<TDocument> where TDocument : class
{
    /// <summary>
    ///     An event that is raised after a document closed.
    /// </summary>
    event EventHandler? DocumentClosed;

    /// <summary>
    ///     Gets the descriptors of the types.
    /// </summary>
    DescriptorMap Descriptors { get; }

    /// <summary>
    ///     Gets the active document, or <see langword="null" /> if no document is open.
    /// </summary>
    TDocument? ActiveDocument { get; }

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
    ///     Checks whether a document is open.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns><see langword="true" /> if the document is open; otherwise, <see langword="false" />.</returns>
    bool IsOpen(TDocument document);

    /// <summary>
    ///     Returns the document that the path of an object starts in.
    /// </summary>
    /// <param name="document">The document of the object.</param>
    /// <returns>The document with the link for a linked document; otherwise, <paramref name="document" />.</returns>
    TDocument GetHostDocument(TDocument document);

    /// <summary>
    ///     Returns the document of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The document, or <see langword="null" /> if the object has none.</returns>
    TDocument? GetDocument(object value);

    /// <summary>
    ///     Checks whether an object belongs to the application and to no document.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true" /> for the application, a part of the ribbon, or another object that exists without an open document; otherwise, <see langword="false" />.</returns>
    bool IsApplicationObject(object value);

    /// <summary>
    ///     Finds the document of an event.
    /// </summary>
    /// <param name="eventArgs">The arguments of the event.</param>
    /// <returns>The document, or <see langword="null" /> if the arguments contain none.</returns>
    /// <remarks>The method reads a member of the arguments. The handler of the event doesn't call it.</remarks>
    TDocument? FindEventDocument(EventArgs eventArgs);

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
    /// <returns>The collection with the children of a part of the ribbon, or the object itself.</returns>
    object GetItemSource(object value);

    /// <summary>
    ///     Returns the ID of an element.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The ID, or <see langword="null" /> if the object isn't an element of a document.</returns>
    long? GetElementId(object value);

    /// <summary>
    ///     Returns the text that is equal for all references to an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The text, or <see langword="null" /> if the Revit API doesn't identify the object.</returns>
    /// <remarks>Two objects of the same type compare their texts.</remarks>
    string? GetIdentity(object value, TDocument? document);

    /// <summary>
    ///     Returns the name of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The title of a view, for example <c>Floor Plan: Level 1</c>, or the name of another element. The name can be empty.</returns>
    string GetElementName(object element);

    /// <summary>
    ///     Finds an element.
    /// </summary>
    /// <param name="document">The document of the element.</param>
    /// <param name="elementId">The ID of the element.</param>
    /// <returns>The element, or <see langword="null" /> if the document doesn't contain it.</returns>
    object? FindElement(TDocument document, long elementId);

    /// <summary>
    ///     Returns the parameters of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The parameters in the order of the Properties palette and then the ones that the palette doesn't show.</returns>
    /// <remarks>An element and a collection of the parameters of one element have parameters. The list of another object is empty.</remarks>
    IReadOnlyList<object> GetParameters(object value);

    /// <summary>
    ///     Finds a parameter of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="key">The name of the <c>BuiltInParameter</c>, the GUID, or the name of the parameter.</param>
    /// <returns>The parameter, or <see langword="null" /> if the object has no such parameter.</returns>
    object? FindParameter(object value, string key);

    /// <summary>
    ///     Describes the declaration of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="owner">The object that <see cref="GetParameters" /> or <see cref="FindParameter" /> received.</param>
    /// <returns>The pending member without its value.</returns>
    InspectedMember DescribeParameter(object parameter, object owner);

    /// <summary>
    ///     Reads the value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="unitSystem">The units of a quantity.</param>
    /// <returns>The value as an <see cref="InspectedValue" />, or the text, the number, or the ID that Revit stores.</returns>
    object ReadParameter(object parameter, UnitSystem unitSystem);

    /// <summary>
    ///     Checks whether an object exists in Revit.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns><see langword="false" /> if Revit deleted the object; otherwise, <see langword="true" />.</returns>
    bool IsValid(object value);

    /// <summary>
    ///     Returns the commands of an object and checks their conditions.
    /// </summary>
    /// <param name="value">The object that a person selected.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The commands, or an empty list if the object has none.</returns>
    IReadOnlyList<ObjectAction> GetActions(object value, TDocument? document);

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

    /// <summary>
    ///     Returns the size of an image.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The numbers of pixels, or <see langword="null" /> if the object isn't an image.</returns>
    (int Width, int Height)? GetImageSize(object value);

    /// <summary>
    ///     Returns the kind of the drawing of an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <returns>The kind, or <see langword="null" /> if the object has no drawing.</returns>
    PreviewKind? GetPreviewKind(Descriptor? descriptor);

    /// <summary>
    ///     Reads the data of the drawing of an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="source">The object.</param>
    /// <param name="request">The request with the units and the limits of an image.</param>
    /// <returns>The data, or <see langword="null" /> if the object has no drawing.</returns>
    ObjectPreview? ReadPreview(Descriptor? descriptor, InspectedSource<TDocument> source, GetPreviewRequest request);

    /// <summary>
    ///     Copies the geometry that Revit can draw in its views.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="value">The object.</param>
    /// <returns>The copy, or <see langword="null" /> if the object has no geometry.</returns>
    ShapeModel? ReadShape(Descriptor? descriptor, object value);

    /// <summary>
    ///     Converts a value of a Revit type that has its own kind in the contract.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The converted value, or <see langword="null" /> if the contract has no kind for the type.</returns>
    InspectedValue? ConvertValue(object value);

    /// <summary>
    ///     Converts the number that a member returned to a unit.
    /// </summary>
    /// <param name="value">The number in the internal unit.</param>
    /// <param name="owner">The object that returned the number.</param>
    /// <param name="member">The member that returned the number.</param>
    /// <param name="document">The document of the object.</param>
    /// <param name="unitSystem">The units of the quantity.</param>
    /// <returns>The converted number, or <see langword="null" /> if Revit doesn't define a specification for the member.</returns>
    QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Converts the quantity that describes an object to a unit.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if the object has none.</param>
    /// <param name="unitSystem">The units of the quantity.</param>
    /// <returns>The converted quantity, or <see langword="null" /> if the descriptor defines none.</returns>
    QuantityValue? ConvertQuantity(Descriptor? descriptor, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Converts the coordinates of a point to a unit.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="document">The document of the object that returned the value, or <see langword="null" /> if the object has none.</param>
    /// <param name="unitSystem">The units of the coordinates.</param>
    /// <returns>The three coordinates, or <see langword="null" /> if the value isn't a point.</returns>
    IReadOnlyList<QuantityValue>? ConvertCoordinates(object value, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Converts a number without a specification to the quantities that it can mean.
    /// </summary>
    /// <param name="value">The finite number in an internal unit.</param>
    /// <param name="document">The document of the object that returned the number, or <see langword="null" /> if the object has none.</param>
    /// <param name="unitSystem">The units of the quantities.</param>
    /// <returns>The number as a length, an area, a volume, and an angle.</returns>
    ConvertNumberResult ConvertNumber(double value, TDocument? document, UnitSystem unitSystem);

    /// <summary>
    ///     Checks whether a type represents a color.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> if the type represents a color; otherwise, <see langword="false" />.</returns>
    bool IsColor(Type type);

    /// <summary>
    ///     Returns the kind of the text that describes a value of a Revit type.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns>The kind of the text that <see cref="ParseArgument" /> converts, or <see cref="ArgumentKind.Unsupported" /> if the method converts no text to a value of the type.</returns>
    ArgumentKind GetArgumentKind(Type type);

    /// <summary>
    ///     Checks whether a document contains the objects of a type, for example the elements.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns><see langword="true" /> if the text of an argument is the ID of an object of the document; otherwise, <see langword="false" />.</returns>
    bool IsDocumentObject(Type type);

    /// <summary>
    ///     Converts the text of an argument to a value of a Revit type.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="type">The type of the parameter.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The value, or <see langword="null" /> if the text doesn't describe a value of the type.</returns>
    object? ParseArgument(string text, Type type, TDocument? document);

    /// <summary>
    ///     Checks whether Revit rejected a call because no transaction is open.
    /// </summary>
    /// <param name="exception">The exception of the call.</param>
    /// <returns><see langword="true" /> if the call requires a transaction; otherwise, <see langword="false" />.</returns>
    bool IsTransactionRequired(Exception exception);

    /// <summary>
    ///     Runs a call in a transaction.
    /// </summary>
    /// <param name="document">The document that the call changes.</param>
    /// <param name="name">The name of the transaction.</param>
    /// <param name="call">The call, which returns <see langword="true" /> to commit the transaction.</param>
    /// <returns>The warnings of Revit.</returns>
    /// <exception cref="Contracts.Errors.ContractException">Revit rolled back the transaction.</exception>
    /// <remarks>An exception of the call rolls back the transaction.</remarks>
    IReadOnlyList<string> RunInTransaction(TDocument document, string name, Func<bool> call);

    /// <summary>
    ///     Assigns a new value to a parameter in the open transaction.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="text">The text of the value in the units of the project.</param>
    /// <param name="reason">When this method returns, contains the message of Revit if the parameter doesn't accept the text and Revit states the reason.</param>
    /// <returns><see langword="true" /> if the parameter has the new value; otherwise, <see langword="false" />.</returns>
    bool TryWriteParameter(object parameter, string text, out string? reason);

    /// <summary>
    ///     Deletes elements in the open transaction.
    /// </summary>
    /// <param name="document">The document with the elements.</param>
    /// <param name="elementIds">The IDs of the elements.</param>
    /// <returns>The number of the deleted elements, which includes the elements that depend on the selected ones.</returns>
    int DeleteElements(TDocument document, IReadOnlyCollection<long> elementIds);
}
