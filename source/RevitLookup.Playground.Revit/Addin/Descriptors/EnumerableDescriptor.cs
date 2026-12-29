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

namespace RevitLookup.Descriptors;

/// <summary>
///     Describes a collection.
/// </summary>
/// <param name="collection">The collection.</param>
/// <remarks>The descriptor of the add-in disables the same methods and contains the collections of the Revit API.</remarks>
internal sealed class EnumerableDescriptor(IEnumerable collection) : Descriptor, IDescriptorEnumerator, IDescriptorConfigurator
{
    /// <inheritdoc />
    public IEnumerator Enumerator => collection.GetEnumerator();

    /// <inheritdoc />
    public bool IsEmpty => !collection.Cast<object?>().Any();

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(IDisposable.Dispose)).Disable();
        configuration.Member(nameof(IEnumerable.GetEnumerator)).Disable();
    }
}
