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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Benchmarks;

/// <summary>
///     Represents a window of Revit without a selection.
/// </summary>
internal sealed class SampleSelection : IRevitSelection<SampleDocument>
{
    /// <inheritdoc />
    public event EventHandler<SelectionChangedEventArgs<SampleDocument>>? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public SelectedReferences<SampleDocument>? GetSelection(SampleDocument document)
    {
        return null;
    }

    /// <inheritdoc />
    public InspectedSource<SampleDocument>? FindObject(SampleDocument document, object reference)
    {
        return null;
    }

    /// <inheritdoc />
    public SelectedReferences<SampleDocument>? FindReferences(InspectedSource<SampleDocument> source)
    {
        return null;
    }

    /// <inheritdoc />
    public IReadOnlyList<object>? GetReferences(object value)
    {
        return null;
    }

    /// <inheritdoc />
    public bool CanShow(InspectedSource<SampleDocument> source)
    {
        return false;
    }

    /// <inheritdoc />
    public void Select(SelectedReferences<SampleDocument> selection)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public void Show(SelectedReferences<SampleDocument> selection)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public InspectedSource<SampleDocument> Pick(PickKind kind)
    {
        throw new NotSupportedException();
    }
}
