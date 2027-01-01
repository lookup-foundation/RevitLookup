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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.Paths;

/// <summary>
///     Creates the texts of the steps that select the items of a collection.
/// </summary>
/// <param name="names">The name of each item, or <see langword="null" /> for an item without a name.</param>
/// <remarks>
///     A step contains the name of the item. If the item has no name or another item has the same name, the step contains the index.
///     A name with a line break also results in an index, because a path has one line.
/// </remarks>
internal sealed class ItemPathSteps(IReadOnlyList<string?> names)
{
    private readonly HashSet<string?> _uniqueNames = [..names.GroupBy(static name => name).Where(static group => group.Count() == 1).Select(static group => group.Key)];

    /// <summary>
    ///     Creates the steps for the variants of a member, whose names state the arguments, or for the items of another collection, which have no names.
    /// </summary>
    /// <param name="collection">The collection.</param>
    /// <returns>The steps.</returns>
    public static ItemPathSteps Create(object collection)
    {
        return new ItemPathSteps(collection is IEnumerable<IVariant> variants ? [..variants.Select(static variant => variant.Description)] : []);
    }

    /// <summary>
    ///     Returns the text of the step that selects an item.
    /// </summary>
    /// <param name="index">The position of the item in the collection.</param>
    /// <returns>The name or the index in square brackets.</returns>
    public string Format(int index)
    {
        return index < names.Count && names[index] is { Length: > 0 } name && _uniqueNames.Contains(name) && !name.Any(char.IsControl) ? InspectionPath.FormatKey(name) : ItemStep.FormatIndex(index);
    }

    /// <summary>
    ///     Finds the item that a step selects by its index or its name.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <returns>The position of the item, or <see langword="null" /> if the names contain no such item.</returns>
    public int? FindIndex(ItemStep step)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (step.Text == ItemStep.FormatIndex(index) || step.IsKey(names[index]))
            {
                return index;
            }
        }

        return null;
    }
}
