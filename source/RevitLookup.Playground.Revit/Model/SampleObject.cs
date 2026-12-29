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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Represents an object of the sample that a client opens.
/// </summary>
/// <param name="type">The full name of the class.</param>
/// <param name="name">The name of the object.</param>
internal class SampleObject(string type, string name)
{
    private Dictionary<string, SampleValue>? _writtenValues;

    /// <summary>
    ///     Gets the full name of the class.
    /// </summary>
    public string Type => type;

    /// <summary>
    ///     Gets the name of the object.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the name that the clients show.
    /// </summary>
    public virtual string Title => Name;

    /// <summary>
    ///     Gets the text of a value that refers to the object.
    /// </summary>
    public virtual string Text => Title;

    /// <summary>
    ///     Gets or initializes the name in the Revit API, which also finds the object, or <see langword="null" /> if it equals <see cref="Name" />.
    /// </summary>
    public string? Alias { get; init; }

    /// <summary>
    ///     Gets or initializes the text that distinguishes the object from its neighbors.
    /// </summary>
    public virtual string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the quantity that describes the object, for example the area of a face, or <see langword="null" /> if the object has none.
    /// </summary>
    public SampleQuantity? Quantity { get; init; }

    /// <summary>
    ///     Gets or initializes the explanation of the object, or <see langword="null" /> if it has none.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    ///     Gets or initializes the path that finds the object from any other one, or <see langword="null" /> if only a member of another object returns it.
    /// </summary>
    public virtual string? Key { get; init; }

    /// <summary>
    ///     Gets or initializes the text that is equal for all references to the object, or <see langword="null" /> if the Revit API doesn't identify it.
    /// </summary>
    public virtual string? Identity { get; init; }

    /// <summary>
    ///     Gets or initializes the members of a class that the Revit API doesn't contain.
    /// </summary>
    public ApiType? Definition { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the object is the class itself, which has only static members.
    /// </summary>
    public bool IsClass { get; init; }

    /// <summary>
    ///     Gets or initializes the function that returns the value of a member, or <see langword="null" /> for a member without a specific value.
    /// </summary>
    public Func<string, SampleValue?>? Values { get; init; }

    /// <summary>
    ///     Gets or initializes the commands that the descriptor of the class declares.
    /// </summary>
    public virtual IReadOnlyList<ObjectAction> Actions { get; init; } = [];

    /// <summary>
    ///     Gets the kind of the drawing, or <see langword="null" /> if the object has none.
    /// </summary>
    public virtual PreviewKind? PreviewKind => Shape is null ? null : Contracts.Inspection.Previews.PreviewKind.Shape;

    /// <summary>
    ///     Gets or initializes the geometry that Revit draws in its views, or <see langword="null" /> if the object has none.
    /// </summary>
    public virtual SampleShape? Shape { get; init; }

    /// <summary>
    ///     Creates the data of a drawing that isn't the shape of the object.
    /// </summary>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The data, or <see langword="null" /> if the object has no other drawing.</returns>
    public virtual ObjectPreview? CreatePreview(ProjectUnits units)
    {
        return null;
    }

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if the sample specifies none.</returns>
    public SampleValue? FindValue(string memberName)
    {
        return _writtenValues is not null && _writtenValues.TryGetValue(memberName, out var value) ? value : GetValue(memberName);
    }

    /// <summary>
    ///     Replaces the value of a member.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The function that restores the previous value.</returns>
    public Action Write(string memberName, SampleValue value)
    {
        var writtenValues = _writtenValues ??= [];
        var hasPreviousValue = writtenValues.TryGetValue(memberName, out var previousValue);
        writtenValues[memberName] = value;

        return () =>
        {
            if (hasPreviousValue)
            {
                writtenValues[memberName] = previousValue;
            }
            else
            {
                writtenValues.Remove(memberName);
            }
        };
    }

    /// <summary>
    ///     Returns the original value of a member.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if the sample specifies none.</returns>
    protected virtual SampleValue? GetValue(string memberName)
    {
        return Values?.Invoke(memberName);
    }
}
