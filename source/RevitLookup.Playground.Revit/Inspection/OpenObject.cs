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

using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents an object with an identifier that a client received.
/// </summary>
internal sealed record OpenObject
{
    /// <summary>
    ///     Gets or initializes the identifier of the object.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets or initializes the path that opens the object again.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the object of the sample.
    /// </summary>
    public required SampleObject Item { get; init; }

    /// <summary>
    ///     Gets or initializes the document that contains the object, or <see langword="null" /> if the object belongs to the application.
    /// </summary>
    public SampleDocument? Document { get; init; }

    /// <summary>
    ///     Gets or initializes the element that is the object or returned it, or <see langword="null" /> if the path contains no element.
    /// </summary>
    public SampleElement? Element { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the object is the arguments of an event or one of their values.
    /// </summary>
    public bool IsFromEvent { get; init; }

    /// <summary>
    ///     Determines whether another identifier refers to the same object.
    /// </summary>
    /// <param name="other">The object with the other identifier.</param>
    /// <returns><see langword="true" /> if both objects have the same path in the same document; otherwise, <see langword="false" />.</returns>
    public bool IsSame(OpenObject other)
    {
        return Path == other.Path && Document == other.Document;
    }

    /// <summary>
    ///     Gets a value indicating whether the document of the object is open and contains its element.
    /// </summary>
    public bool Exists => Document?.Host is not { IsClosed: true } && Element is not { IsDeleted: true };
}
