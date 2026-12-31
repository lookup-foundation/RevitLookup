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

namespace RevitLookup.Playground.Revit.Model.Descriptors;

/// <summary>
///     Describes a collection of the emulated Revit that has a name or a quantity.
/// </summary>
/// <param name="collection">The collection.</param>
/// <param name="name">The name in the window, or <see langword="null" /> for the text that LookupEngine selects.</param>
internal sealed class SampleCollectionDescriptor(IEnumerable collection, string? name = null) : SampleDescriptor(name), IDescriptorEnumerator
{
    /// <inheritdoc />
    public IEnumerator Enumerator => collection.GetEnumerator();

    /// <inheritdoc />
    public bool IsEmpty => !collection.Cast<object?>().Any();

    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        base.Configure(configuration);
        configuration.Member(nameof(IEnumerable.GetEnumerator)).Disable();
    }
}
