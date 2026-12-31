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
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Selection;

/// <summary>
///     Defines a contract that reads and changes the selection in the window of Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls a method that doesn't state another thread in its remarks.</remarks>
internal interface IRevitSelection<TDocument> where TDocument : class
{
    /// <summary>
    ///     An event that is raised after a change of the selection.
    /// </summary>
    /// <remarks>The Revit thread raises the event once for each distinct selection of a document.</remarks>
    event EventHandler<SelectedReferences<TDocument>>? Changed;

    /// <summary>
    ///     Returns the selection of a document.
    /// </summary>
    /// <param name="document">The open document.</param>
    /// <returns>The references and their document, or <see langword="null" /> if a link loaded the document.</returns>
    SelectedReferences<TDocument>? GetSelection(TDocument document);

    /// <summary>
    ///     Finds the object that a reference selects.
    /// </summary>
    /// <param name="document">The document of the reference.</param>
    /// <param name="reference">The reference from <see cref="Changed" />.</param>
    /// <returns>The object with its path, or <see langword="null" /> if the document doesn't contain it.</returns>
    InspectedSource<TDocument>? FindObject(TDocument document, object reference);

    /// <summary>
    ///     Finds the references that select an object.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <returns>The references and their document, or <see langword="null" /> if Revit can't select the object.</returns>
    SelectedReferences<TDocument>? FindReferences(InspectedSource<TDocument> source);

    /// <summary>
    ///     Returns the references that the commands "Select in Revit" and "Zoom to Selection" of an object select.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The references, an empty list if both commands are disabled, or <see langword="null" /> if the object has none of them.</returns>
    IReadOnlyList<object>? GetReferences(object value);

    /// <summary>
    ///     Checks whether a view can show an object.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <returns><see langword="true" /> if the object has a place in the model of its window; otherwise, <see langword="false" />.</returns>
    bool CanShow(InspectedSource<TDocument> source);

    /// <summary>
    ///     Replaces the selection.
    /// </summary>
    /// <param name="selection">The references and their document.</param>
    /// <remarks>If the selection changes, the method raises <see cref="Changed" /> before it returns.</remarks>
    void Select(SelectedReferences<TDocument> selection);

    /// <summary>
    ///     Replaces the selection and moves a view of the document to it.
    /// </summary>
    /// <param name="selection">The references and their document.</param>
    /// <remarks>If the selection changes, the method raises <see cref="Changed" /> before it returns.</remarks>
    void Show(SelectedReferences<TDocument> selection);

    /// <summary>
    ///     Waits until the person picks an object in the active view.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the pick.</param>
    /// <returns>
    ///     A task that represents the asynchronous pick.
    ///     The task result contains the picked object with its path, or <see langword="null" /> if the person canceled the pick.
    /// </returns>
    /// <remarks>Any thread can call the method.</remarks>
    Task<InspectedSource<TDocument>?> PickAsync(PickKind kind, CancellationToken cancellationToken);
}
