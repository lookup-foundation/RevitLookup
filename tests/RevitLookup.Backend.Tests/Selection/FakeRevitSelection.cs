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
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Tests.Selection;

/// <summary>
///     Represents the selection of a window whose references are the IDs of elements and the layers of walls.
/// </summary>
/// <remarks>A layer represents a part of an element, for example a face. The path of a selected layer differs from the path that opened it, as in Revit.</remarks>
internal sealed class FakeRevitSelection : IRevitSelection<SampleDocument>
{
    /// <inheritdoc />
    public event EventHandler<SelectionChangedEventArgs<SampleDocument>>? Changed;

    /// <summary>
    ///     Gets or sets the last selection, or <see langword="null" /> if a person selected nothing.
    /// </summary>
    public SelectedReferences<SampleDocument>? Current { get; set; }

    /// <summary>
    ///     Gets the selections that the clients requested, with a value indicating whether a view shows them.
    /// </summary>
    public List<(string DocumentId, string ElementIds, bool IsShown)> Selections { get; } = [];

    /// <summary>
    ///     Gets or sets the function that returns the object that the person picks, or <see langword="null" /> if the person cancels the pick.
    /// </summary>
    public Func<InspectedSource<SampleDocument>?> PickObject { get; set; } = static () => null;

    /// <summary>
    ///     Gets the kind of the last pick.
    /// </summary>
    public PickKind? PickKind { get; private set; }

    /// <summary>
    ///     Selects elements as a person does in a view.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="elementIds">The IDs of the elements.</param>
    public void Change(SampleDocument document, params long[] elementIds)
    {
        Raise(new SelectedReferences<SampleDocument>(document, [..elementIds.Cast<object>()]));
    }

    /// <inheritdoc />
    public SelectedReferences<SampleDocument> GetSelection(SampleDocument document)
    {
        return Current is { } current && current.Document == document ? current : new SelectedReferences<SampleDocument>(document, []);
    }

    /// <inheritdoc />
    public InspectedSource<SampleDocument>? FindObject(SampleDocument document, object reference)
    {
        if (reference is SampleLayer layer)
        {
            return new InspectedSource<SampleDocument>(layer, document, "101.GetGeometryObjectFromReference()");
        }

        return document.Elements.TryGetValue((long)reference, out var element) ? new InspectedSource<SampleDocument>(element, document, $"{reference}") : null;
    }

    /// <inheritdoc />
    public SelectedReferences<SampleDocument>? FindReferences(InspectedSource<SampleDocument> source)
    {
        return source.Value switch
        {
            SampleElement element => new SelectedReferences<SampleDocument>(element.Document.Host ?? element.Document, [element.Id]),
            SampleLayer layer => new SelectedReferences<SampleDocument>(source.Document!, [layer]),
            _ => null
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<object>? GetReferences(object value)
    {
        return value switch
        {
            SampleElement element => [element.Id],
            SampleLayer { IsValid: var isValid } layer => isValid ? [layer] : [],
            _ => null
        };
    }

    /// <inheritdoc />
    public bool CanShow(InspectedSource<SampleDocument> source)
    {
        return source.Value is not SampleWallType;
    }

    /// <inheritdoc />
    public void Select(SelectedReferences<SampleDocument> selection)
    {
        Selections.Add((selection.Document.Id, string.Join(",", selection.References), IsShown: false));
        Raise(selection);
    }

    /// <inheritdoc />
    public void Show(SelectedReferences<SampleDocument> selection)
    {
        Selections.Add((selection.Document.Id, string.Join(",", selection.References), IsShown: true));
        Raise(selection);
    }

    /// <inheritdoc />
    public InspectedSource<SampleDocument>? Pick(PickKind kind)
    {
        PickKind = kind;

        return PickObject();
    }

    private void Raise(SelectedReferences<SampleDocument> selection)
    {
        if (Current is { } current && current.Document == selection.Document && current.References.SequenceEqual(selection.References))
        {
            return;
        }

        Current = selection;
        Changed?.Invoke(this, new SelectionChangedEventArgs<SampleDocument>(selection));
    }
}
