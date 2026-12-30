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

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents an object that a request reads, together with its place.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="Value">The object.</param>
/// <param name="Document">The document that the members of the object receive.</param>
/// <param name="Path">The path that opens the object.</param>
internal sealed record InspectedSource<TDocument>(object Value, TDocument? Document, string Path) where TDocument : class
{
    /// <summary>
    ///     Gets or initializes the type of the member that returned <see cref="Value" />, or <see langword="null" /> if it is unknown.
    /// </summary>
    public Type? DeclaredType { get; init; }

    /// <summary>
    ///     Gets the type whose members the object shows.
    /// </summary>
    public ObjectType Type => ObjectType.FromValue(Value, DeclaredType);

    /// <summary>
    ///     Gets or initializes the name of a variant as a path writes it between the brackets, or <see langword="null" /> if the object isn't an item with a name.
    /// </summary>
    public string? Key { get; init; }

    /// <summary>
    ///     Gets or initializes the text that distinguishes the object from the other results of its member.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the exception of the call that returns the object, or <see langword="null" /> if the call succeeded.
    /// </summary>
    /// <remarks>Only a variant has an exception, and <see cref="Value" /> replaces its missing object.</remarks>
    public Exception? Exception { get; init; }

    /// <summary>
    ///     Gets or initializes the items of a collection that calculates them during each enumeration, or <see langword="null" /> if no request stored them.
    /// </summary>
    public IReadOnlyList<object?>? Items { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the descriptor of <see cref="Value" /> can return another object in place of it.
    /// </summary>
    public bool IsRedirectable { get; init; }
}
