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

using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Represents an open object of Revit.
/// </summary>
public sealed record InspectedObject
{
    /// <summary>
    ///     Gets or initializes the identifier of the object, which is valid until the connection closes or the client releases the object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the start of the path to a value of the object, for example the ID of an element.
    /// </summary>
    /// <remarks>The path of an element in a linked document starts with the ID of the link, for example <c>731204.GetLinkDocument().850211</c>.</remarks>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the object.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the text that distinguishes the object from its neighbors.
    /// </summary>
    /// <remarks>If the object has a <see cref="Quantity" />, its text is the end of the description.</remarks>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the quantity that describes the object, for example the area of a face, or <see langword="null" /> if the object has none.
    /// </summary>
    public QuantityValue? Quantity { get; init; }

    /// <summary>
    ///     Gets or initializes the explanation of a rule, an updater, a service, or a schema, or <see langword="null" /> if the object has none.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    ///     Gets or initializes the full name of the class.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    ///     Gets or initializes the full names of the base classes, from the nearest one.
    /// </summary>
    public required IReadOnlyList<string> BaseTypes { get; init; }

    /// <summary>
    ///     Gets or initializes the document and the ID of the element, or <see langword="null" /> if the object isn't an element.
    /// </summary>
    public ElementReference? Element { get; init; }

    /// <summary>
    ///     Gets or initializes the number of the items, or <see langword="null" /> if the object isn't a collection.
    /// </summary>
    public int? ItemCount { get; init; }

    /// <summary>
    ///     Gets or initializes the kind of the drawing in the details, or <see langword="null" /> if the object has none.
    /// </summary>
    public PreviewKind? PreviewKind { get; init; }

    /// <summary>
    ///     Gets or initializes the commands of the object.
    /// </summary>
    /// <remarks>If a request describes several objects, the list is empty, because the condition of a command reads the model.</remarks>
    public required IReadOnlyList<ObjectAction> Actions { get; init; }
}
