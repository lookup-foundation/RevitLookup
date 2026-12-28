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

using System.Globalization;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the content of one step of the breadcrumbs.
/// </summary>
internal closed record InspectorTarget
{
    private const string ViewType = "Autodesk.Revit.DB.View";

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
    ///     Gets the C# expression of the previous step that returns the content, or <see langword="null" /> if it has none.
    /// </summary>
    public CodeExpression? Code { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit finds the content by its path.
    /// </summary>
    /// <value>Defaults to <see langword="false" />, for example for an argument of an event and for the result of a member that a person evaluated.</value>
    public bool HasPath { get; init; }

    /// <summary>
    ///     Gets the identifiers of the objects that the step reads.
    /// </summary>
    public IReadOnlyList<string> ObjectIds => this switch
    {
        ObjectTarget item => [item.ObjectId],
        CollectionTarget collection => [collection.ObjectId],
        SelectionTarget selection => selection.SelectedIds
    };

    /// <summary>
    ///     Returns the name of the first step.
    /// </summary>
    /// <param name="inspectedObject">The object of the step.</param>
    /// <returns>The class with the ID of an element, for example <c>Wall 850211</c>, or the name of a view and of an object that isn't an element.</returns>
    /// <remarks>An element often has the name of its type. The name of a view belongs to one view.</remarks>
    public static string GetName(InspectedObject inspectedObject)
    {
        var isView = inspectedObject.Type == ViewType || inspectedObject.BaseTypes.Contains(ViewType);

        return inspectedObject.Element is { } element && !isView ? $"{TypeName.Shorten(inspectedObject.Type)} {element.ElementId}" : inspectedObject.Name;
    }

    /// <summary>
    ///     Creates an <see cref="InspectorTarget" /> from the value of a member.
    /// </summary>
    /// <param name="member">The member with its value.</param>
    /// <param name="code">The C# expression that returns the value, or <see langword="null" />.</param>
    /// <returns>The <see cref="InspectorTarget" />, or <see langword="null" /> if the value is neither an object, nor an image, nor a collection with items.</returns>
    public static InspectorTarget? Create(InspectedMember member, CodeExpression? code)
    {
        return member.Value switch
        {
            ObjectValue or ImageValue => new ObjectTarget { ObjectId = member.Value.ObjectId!, Name = member.DisplayName, Code = code },
            CollectionValue { ItemCount: > 0 } value => new CollectionTarget { ObjectId = value.ObjectId, Name = string.Create(CultureInfo.InvariantCulture, $"{member.DisplayName} ({value.ItemCount:N0})"), Code = code },
            _ => null
        };
    }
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

    /// <summary>
    ///     Gets a value indicating whether the object is a parameter of an element.
    /// </summary>
    public bool IsParameter { get; init; }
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
