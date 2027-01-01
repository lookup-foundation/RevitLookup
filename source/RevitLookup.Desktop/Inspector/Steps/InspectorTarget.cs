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
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects.Copying;

namespace RevitLookup.Desktop.Inspector.Steps;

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
    ///     Gets the path that opens the content again, or <see langword="null" /> if Revit doesn't find the content by a path, for example an argument of an event and the result of a member that a person evaluated.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    ///     Gets the identifiers of the objects that the step reads.
    /// </summary>
    public IReadOnlyList<string> ObjectIds => this switch
    {
        MembersTarget item => [item.ObjectId],
        CollectionTarget collection => [collection.ObjectId],
        SelectionTarget selection => selection.SelectedIds,
        ValuesTarget values => values.OwnerIds
    };

    /// <summary>
    ///     Gets a value indicating whether the content is only parameters.
    /// </summary>
    public bool HasOnlyParameters => this is ParametersTarget or SelectionTarget { Parameters: not null };

    /// <summary>
    ///     Creates an <see cref="InspectorTarget" /> with the same content and its current identifier.
    /// </summary>
    /// <param name="objectId">The identifier of the object that Revit opened again.</param>
    /// <returns>The <see cref="InspectorTarget" />. A set of several objects doesn't change.</returns>
    public InspectorTarget WithObject(string objectId)
    {
        return this switch
        {
            MembersTarget item => item with { ObjectId = objectId },
            CollectionTarget collection => collection with { ObjectId = objectId },
            SelectionTarget or ValuesTarget => this
        };
    }

    /// <summary>
    ///     Creates an <see cref="InspectorTarget" /> with the same content and the number of its objects in the name.
    /// </summary>
    /// <param name="objectCount">The number of the objects.</param>
    /// <returns>The <see cref="InspectorTarget" />. Only the name of a <see cref="ValuesTarget" /> changes.</returns>
    public InspectorTarget WithCount(int objectCount)
    {
        return this is ValuesTarget values ? values with { Name = string.Create(CultureInfo.InvariantCulture, $"{values.MemberName} ({objectCount:N0})") } : this;
    }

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
    /// <param name="owner">The object with the member.</param>
    /// <returns>The <see cref="InspectorTarget" />, or <see langword="null" /> if the value is neither an object, nor an image, nor a collection with items.</returns>
    public static InspectorTarget? Create(InspectedMember member, CodeExpression? code, CopiedObject? owner)
    {
        return member.Value switch
        {
            ObjectValue or ImageValue => new ObjectTarget { ObjectId = member.Value.ObjectId!, Name = member.DisplayName, Code = code },
            CollectionValue { ItemCount: > 0 } value => new CollectionTarget { ObjectId = value.ObjectId, Name = string.Create(CultureInfo.InvariantCulture, $"{member.DisplayName} ({value.ItemCount:N0})"), Code = code, Element = owner?.Content.Element is null ? null : owner },
            _ => null
        };
    }
}

/// <summary>
///     Represents a list of members with their values.
/// </summary>
internal closed record MembersTarget : InspectorTarget
{
    /// <summary>
    ///     Gets the identifier of the object with the members.
    /// </summary>
    public required string ObjectId { get; init; }
}

/// <summary>
///     Represents an object with its members.
/// </summary>
internal sealed record ObjectTarget : MembersTarget;

/// <summary>
///     Represents the parameters that a member of an element returned.
/// </summary>
internal sealed record ParametersTarget : MembersTarget
{
    /// <summary>
    ///     Gets the element with the parameters.
    /// </summary>
    public required CopiedObject Element { get; init; }

    /// <summary>
    ///     Gets the parameters without their values.
    /// </summary>
    public required IReadOnlyList<InspectedMember> Parameters { get; init; }
}

/// <summary>
///     Represents a list of objects.
/// </summary>
internal closed record ItemsTarget : InspectorTarget
{
    /// <summary>
    ///     Gets a value indicating whether the list shows the objects in place of their members.
    /// </summary>
    public bool HasObjectList => this is CollectionTarget or ValuesTarget { HasItems: true };

    /// <summary>
    ///     Gets the declaration of the member that a person opened for each object of a set, or <see langword="null" />.
    /// </summary>
    public string? Signature { get; init; }
}

/// <summary>
///     Represents a collection with its items.
/// </summary>
internal sealed record CollectionTarget : ItemsTarget
{
    /// <summary>
    ///     Gets the identifier of the collection.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets the element whose member returned the collection, or <see langword="null" /> if another object returned it.
    /// </summary>
    public CopiedObject? Element { get; init; }

    /// <summary>
    ///     Creates a <see cref="ParametersTarget" /> from the collection.
    /// </summary>
    /// <param name="parameters">The parameters that Revit returned for the collection.</param>
    /// <returns>The <see cref="ParametersTarget" />, or <see langword="null" /> if the collection contains other objects.</returns>
    public ParametersTarget? CreateParameters(IReadOnlyList<InspectedMember> parameters)
    {
        return Element is null || parameters.Count == 0 ? null : new ParametersTarget { ObjectId = ObjectId, Name = Name, DocumentId = DocumentId, Code = Code, Path = Path, Element = Element, Parameters = parameters };
    }
}

/// <summary>
///     Represents several objects that a person selected in the tree or by a value.
/// </summary>
internal sealed record SelectionTarget : ItemsTarget
{
    /// <summary>
    ///     Gets the identifiers of the selected objects.
    /// </summary>
    public required IReadOnlyList<string> SelectedIds { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the objects are the part of the previous step that has one value.
    /// </summary>
    public bool IsFiltered { get; init; }

    /// <summary>
    ///     Gets the values that Revit returned for the previous step, or <see langword="null" /> if the step reads them.
    /// </summary>
    public ObjectComparison? Comparison { get; init; }

    /// <summary>
    ///     Gets the parameters that the step compares, or <see langword="null" /> if it compares all members.
    /// </summary>
    public IReadOnlySet<MemberKey>? Parameters { get; init; }

    /// <summary>
    ///     Gets the branches of the tree that contain the first objects, in the order of the objects.
    /// </summary>
    public IReadOnlyList<ObjectGroup> Groups { get; init; } = [];
}

/// <summary>
///     Represents the objects that a member returns for the objects of a set.
/// </summary>
internal sealed record ValuesTarget : ItemsTarget
{
    /// <summary>
    ///     Gets the identifiers of the objects of the set.
    /// </summary>
    public required IReadOnlyList<string> OwnerIds { get; init; }

    /// <summary>
    ///     Gets the name of the member.
    /// </summary>
    public required string MemberName { get; init; }

    /// <summary>
    ///     Gets the path from an object of the set to the member.
    /// </summary>
    public required string MemberPath { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the member returns collections, and the step contains their items.
    /// </summary>
    public required bool HasItems { get; init; }
}
