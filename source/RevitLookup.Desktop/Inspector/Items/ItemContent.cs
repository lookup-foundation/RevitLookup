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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Represents the texts and the value of an object in a list of objects.
/// </summary>
internal sealed record ItemContent
{
    /// <summary>
    ///     Gets the text in the first column.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the name of the object.
    /// </summary>
    public required string ObjectName { get; init; }

    /// <summary>
    ///     Gets the description, or <see langword="null" /> if the object has none.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets the value, or <see langword="null" /> if Revit returned none.
    /// </summary>
    public InspectedValue? Value { get; init; }

    /// <summary>
    ///     Gets the number of digits after the point in <see cref="Value" />, or <see langword="null" /> for all digits.
    /// </summary>
    public int? DecimalDigitCount { get; init; }

    /// <summary>
    ///     Gets the reason why the object doesn't exist or Revit returned no description, or <see langword="null" />.
    /// </summary>
    public InspectorFailure? Failure { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the model doesn't contain the object.
    /// </summary>
    public bool IsDeleted => Failure == InspectorFailure.ObjectDeleted;
}
