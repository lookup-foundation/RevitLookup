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

using System.Collections;
using Autodesk.Revit.DB;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Represents an object of the emulated Revit that contains other objects.
/// </summary>
/// <param name="getItems">The function that returns the objects during each request. An element of the sample model represents its object.</param>
/// <remarks>Each reading of the object returns the current objects, because RevitLookup stores the items of an object that isn't an <see cref="ICollection" />.</remarks>
internal sealed class ItemSource(Func<IEnumerable<object>> getItems) : APIObject, ICollection
{
    /// <summary>
    ///     Gets the same objects as the value of a member.
    /// </summary>
    public IList<object> Items => [.. getItems.Invoke().Select(static item => item is SampleElement element ? element.Object : item)];

    /// <summary>
    ///     Gets the material, which the object doesn't have.
    /// </summary>
    public Material? MaterialElement => null;

    int ICollection.Count => getItems.Invoke().Count();
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;

    /// <inheritdoc />
    public IEnumerator GetEnumerator()
    {
        return Items.GetEnumerator();
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ((ICollection)Items.ToArray()).CopyTo(array, index);
    }
}
