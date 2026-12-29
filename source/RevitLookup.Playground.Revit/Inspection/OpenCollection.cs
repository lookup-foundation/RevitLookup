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
///     Represents a collection that a client opens by its identifier.
/// </summary>
/// <param name="type">The full name of the class.</param>
/// <param name="collection">The collection of the sample.</param>
internal sealed class OpenCollection(string type, SampleCollection collection) : SampleObject(type, collection.Text)
{
    /// <summary>
    ///     Gets the items.
    /// </summary>
    public IReadOnlyList<SampleObject> Items => field ??= collection.GetItems().ToArray();

    /// <summary>
    ///     Gets the parameters in the order of their element, or an empty list if the collection contains other objects or the parameters of several elements.
    /// </summary>
    public IReadOnlyList<SampleParameter> Parameters
    {
        get
        {
            var parameters = Items.OfType<SampleParameter>().ToHashSet();
            var elements = parameters.Select(static parameter => parameter.Element).Distinct().ToArray();

            return elements is [var element] && parameters.Count == Items.Count ? element.Parameters.Where(parameters.Contains).ToArray() : [];
        }
    }
}
