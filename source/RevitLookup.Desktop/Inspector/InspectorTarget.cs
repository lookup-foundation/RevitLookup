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

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the content of one step of the breadcrumbs.
/// </summary>
internal closed record InspectorTarget
{
    /// <summary>
    ///     Gets the name of the step.
    /// </summary>
    /// <value>An empty text if only Revit knows the name.</value>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    ///     Gets the identifier of the document that contains the previous step, or <see langword="null" /> if that step belongs to the application.
    /// </summary>
    public string? DocumentId { get; init; }

    /// <summary>
    ///     Gets the identifiers of the objects that the step reads.
    /// </summary>
    public IReadOnlyList<string> ObjectIds => this switch
    {
        ObjectTarget item => [item.ObjectId],
        CollectionTarget collection => [collection.ObjectId],
        SelectionTarget selection => selection.SelectedIds
    };
}

/// <summary>
///     Represents an object with its members.
/// </summary>
internal sealed record ObjectTarget : InspectorTarget
{
    /// <summary>
    ///     Gets the identifier of the object.
    /// </summary>
    public required string ObjectId { get; init; }
}

/// <summary>
///     Represents a list of objects.
/// </summary>
internal closed record ItemsTarget : InspectorTarget;

/// <summary>
///     Represents a collection with its items.
/// </summary>
internal sealed record CollectionTarget : ItemsTarget
{
    /// <summary>
    ///     Gets the identifier of the collection.
    /// </summary>
    public required string ObjectId { get; init; }
}

/// <summary>
///     Represents several objects that a person selected.
/// </summary>
internal sealed record SelectionTarget : ItemsTarget
{
    /// <summary>
    ///     Gets the identifiers of the selected objects.
    /// </summary>
    public required IReadOnlyList<string> SelectedIds { get; init; }
}
