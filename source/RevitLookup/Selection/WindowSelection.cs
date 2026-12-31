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

using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Descriptors.Elements;
using RevitLookup.Inspection.Objects;
using RevitLookup.Threading;
using ObjectType = Autodesk.Revit.UI.Selection.ObjectType;
#if REVIT2023_OR_GREATER
using RevitLookup.Descriptors.Geometry;
#endif

namespace RevitLookup.Selection;

/// <summary>
///     Represents the selection in the window of this Revit.
/// </summary>
/// <remarks>
///     A selected element has its ID as the reference.
///     Another selected part of a model has a <see cref="Reference" />, which requires Revit 2023.
/// </remarks>
internal sealed class WindowSelection : IRevitSelection<Document>
{
    private readonly IRevitDocuments<Document> _documents;
    private readonly IRevitElements<Document> _elements;

    /// <summary>
    ///     The last selection of each open document.
    /// </summary>
    private readonly Dictionary<string, HashSet<ReferenceKey>> _lastSelections = [];

    private readonly IRevitObjects<Document> _revitObjects;
    private readonly RevitThread _revitThread;

    /// <summary>
    ///     Initializes a new instance of the <see cref="WindowSelection" /> class.
    /// </summary>
    /// <param name="application">The application with the window.</param>
    /// <param name="revitThread">The thread that runs the picks.</param>
    /// <param name="documents">The documents of Revit.</param>
    /// <param name="elements">The elements of the documents.</param>
    /// <param name="revitObjects">The finder of the objects of Revit.</param>
    /// <remarks>Before Revit 2023, the API has no event for the selection. The class compares the selection when Revit is idle.</remarks>
    public WindowSelection(UIControlledApplication application, RevitThread revitThread, IRevitDocuments<Document> documents, IRevitElements<Document> elements, IRevitObjects<Document> revitObjects)
    {
        _revitThread = revitThread;
        _documents = documents;
        _elements = elements;
        _revitObjects = revitObjects;
        documents.DocumentClosed += OnDocumentsDocumentClosed;
#if REVIT2023_OR_GREATER
        application.SelectionChanged += OnApplicationSelectionChanged;
#else
        application.Idling += OnApplicationIdling;
#endif
    }

    /// <inheritdoc />
    public event EventHandler<SelectedReferences<Document>>? Changed;

    /// <inheritdoc />
    public SelectedReferences<Document>? GetSelection(Document document)
    {
        if (document.IsLinked)
        {
            return null;
        }

        using var uiDocument = new UIDocument(document);

        return new SelectedReferences<Document>(document, ReadReferences(uiDocument));
    }

    /// <inheritdoc />
    public InspectedSource<Document>? FindObject(Document document, object reference)
    {
        return reference is ElementId elementId ? CreateSource(document.GetElement(elementId), document) : FindObject(document, (Reference)reference);
    }

    /// <inheritdoc />
    /// <remarks>An object of a linked document has one reference for each instance of the link in the active document, or in another open one if the active document has no such link.</remarks>
    public SelectedReferences<Document>? FindReferences(InspectedSource<Document> source)
    {
        if (source.Document is not { } document)
        {
            return null;
        }

        if (!document.IsLinked && _elements.GetElementId(source.Value)?.ToElementId() is { } elementId)
        {
            return new SelectedReferences<Document>(document, [elementId]);
        }

#if REVIT2023_OR_GREATER
        var references = GeometryReferences.Find(source.Value);

        if (document.IsLinked)
        {
            (document, references) = FindLinkReferences(references, document);
        }

        return references.Count == 0 ? null : new SelectedReferences<Document>(document, references);
#else
        return null;
#endif
    }

    /// <inheritdoc />
    public bool CanShow(InspectedSource<Document> source)
    {
        return source.Document is { IsLinked: false } && ShowElementAction.CanBeInView(source.Value);
    }

    /// <inheritdoc />
    /// <remarks>Revit can omit its event for a selection that an add-in changed, and the method raises <see cref="Changed" /> itself.</remarks>
    public void Select(SelectedReferences<Document> selection)
    {
        using var uiDocument = new UIDocument(selection.Document);
        Select(uiDocument, selection.References);
    }

    /// <inheritdoc />
    public void Show(SelectedReferences<Document> selection)
    {
        using var uiDocument = new UIDocument(selection.Document);
        var elementIds = selection.References.Select(static reference => reference as ElementId ?? ((Reference)reference).ElementId).Distinct().ToList();

        uiDocument.ShowElements(elementIds);
        Select(uiDocument, selection.References);
    }

    /// <inheritdoc />
    /// <remarks>
    ///     The pick runs outside <see cref="RevitQueue" />, which reports the pick as an active command to the other requests.
    ///     The cancellation completes the task immediately. Revit ends the pick when it processes the message of the Esc key.
    /// </remarks>
    public async Task<InspectedSource<Document>?> PickAsync(PickKind kind, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var completion = new TaskCompletionSource<InspectedSource<Document>?>(TaskCreationOptions.RunContinuationsAsynchronously);

        if (!_revitThread.TryPostInteraction(RunPick))
        {
            throw new InvalidOperationException("Revit rejected the external event of the pick.");
        }

        using (cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken)))
        {
            return await completion.Task.ConfigureAwait(false);
        }

        void RunPick()
        {
            // The client can cancel the pick before Revit starts it
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                using (cancellationToken.Register(_revitThread.CancelInteraction))
                {
                    var picked = Pick(kind);

                    // The Esc key can end the pick before the cancellation of the task
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        completion.TrySetResult(picked);
                    }
                }
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        }
    }

#if REVIT2023_OR_GREATER
    private void OnApplicationSelectionChanged(object? sender, SelectionChangedEventArgs eventArgs)
    {
        RaiseChanged(eventArgs.GetDocument(), [..eventArgs.GetReferences()]);
    }
#else
    private void OnApplicationIdling(object? sender, IdlingEventArgs eventArgs)
    {
        if (Changed is not null && RevitContext.ActiveUiDocument is { } uiDocument)
        {
            RaiseChanged(uiDocument.Document, ReadReferences(uiDocument));
        }
    }
#endif

    private void OnDocumentsDocumentClosed(object? sender, EventArgs eventArgs)
    {
        foreach (var documentId in _lastSelections.Keys.Where(documentId => _documents.FindDocument(documentId) is null).ToArray())
        {
            _lastSelections.Remove(documentId);
        }
    }

    private static IReadOnlyList<object> ReadReferences(UIDocument uiDocument)
    {
#if REVIT2023_OR_GREATER
        return [..uiDocument.Selection.GetReferences()];
#else
        return [..uiDocument.Selection.GetElementIds()];
#endif
    }

    private void RaiseChanged(Document document, IReadOnlyList<object> references)
    {
        var documentId = _documents.GetDocumentId(document);
        var selection = references.Select(reference => ReferenceKey.Create(reference, document)).ToHashSet();

        if (_lastSelections.TryGetValue(documentId, out var lastSelection) ? selection.SetEquals(lastSelection) : selection.Count == 0)
        {
            return;
        }

        _lastSelections[documentId] = selection;
        Changed?.Invoke(this, new SelectedReferences<Document>(document, references));
    }

    private void Select(UIDocument uiDocument, IReadOnlyList<object> references)
    {
#if REVIT2023_OR_GREATER
        if (references.Any(static reference => reference is Reference))
        {
            uiDocument.Selection.SetReferences([..references.Select(reference => reference as Reference ?? new Reference(uiDocument.Document.GetElement((ElementId)reference)))]);
            RaiseChanged(uiDocument.Document, ReadReferences(uiDocument));

            return;
        }
#endif

        uiDocument.Selection.SetElementIds([..references.Cast<ElementId>()]);
        RaiseChanged(uiDocument.Document, ReadReferences(uiDocument));
    }

    /// <summary>
    ///     Runs the command of Revit that asks for an object.
    /// </summary>
    /// <returns>The object, or <see langword="null" /> if the person pressed Esc.</returns>
    private InspectedSource<Document>? Pick(PickKind kind)
    {
        var uiDocument = RevitContext.ActiveUiDocument ?? throw new ContractException(new DocumentClosedError());
        var (objectType, prompt) = kind switch
        {
            PickKind.Face => (ObjectType.Face, "Select a face"),
            PickKind.Edge => (ObjectType.Edge, "Select an edge"),
            PickKind.Point => (ObjectType.PointOnElement, "Select a point on an element"),
            PickKind.SubElement => (ObjectType.Subelement, "Select a subelement"),
            PickKind.LinkedElement => (ObjectType.LinkedElement, "Select a linked element"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
        };

        try
        {
            var document = uiDocument.Document;
            var reference = uiDocument.Selection.PickObject(objectType, prompt);

            return kind switch
            {
                PickKind.Point => reference.GlobalPoint is { } point ? new InspectedSource<Document>(point, document, $"{_revitObjects.GetPathStart(document.GetElement(reference))}.{nameof(Reference.GlobalPoint)}") : null,
                PickKind.SubElement => CreateSubelementSource(document, reference),
                _ => FindObject(document, reference)
            };
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return null;
        }
    }

    private InspectedSource<Document>? FindObject(Document document, Reference reference)
    {
        if (reference.LinkedElementId != ElementId.InvalidElementId)
        {
            var linkedDocument = (document.GetElement(reference.ElementId) as RevitLinkInstance)?.GetLinkDocument();

            return linkedDocument is null ? null : CreateSource(linkedDocument.GetElement(reference.LinkedElementId), linkedDocument);
        }

        if (reference.ElementReferenceType is ElementReferenceType.REFERENCE_TYPE_SUBELEMENT)
        {
            return CreateSubelementSource(document, reference);
        }

        var element = document.GetElement(reference);

        if (reference.ElementReferenceType is ElementReferenceType.REFERENCE_TYPE_NONE || element?.GetGeometryObjectFromReference(reference) is not { } geometry)
        {
            return CreateSource(element, document);
        }

        return new InspectedSource<Document>(geometry, document, $"{_revitObjects.GetPathStart(element)}.{nameof(Element.GetGeometryObjectFromReference)}()");
    }

    /// <summary>
    ///     Finds a subelement.
    /// </summary>
    /// <remarks>For a reference to a whole element, Revit returns a <see cref="Subelement" /> that represents the element.</remarks>
    private InspectedSource<Document>? CreateSubelementSource(Document document, Reference reference)
    {
        if (document.GetSubelement(reference) is not { } subelement)
        {
            return null;
        }

        var elementPath = _revitObjects.GetPathStart(subelement.Element)!;
        var index = subelement.Element.GetSubelements().ToList().FindIndex(sibling => sibling.UniqueId == subelement.UniqueId);

        return new InspectedSource<Document>(subelement, document, index < 0 ? elementPath : $"{elementPath}.{nameof(Element.GetSubelements)}()[{index}]");
    }

    private InspectedSource<Document>? CreateSource(Element? element, Document document)
    {
        return element is null ? null : new InspectedSource<Document>(element, document, _revitObjects.GetPathStart(element)!);
    }
#if REVIT2023_OR_GREATER

    private (Document Document, IReadOnlyList<Reference> References) FindLinkReferences(IReadOnlyList<Reference> references, Document linkedDocument)
    {
        if (_documents.ActiveDocument is { } activeDocument && CreateLinkReferences(references, linkedDocument, activeDocument) is { Count: > 0 } activeReferences)
        {
            return (activeDocument, activeReferences);
        }

        var hostDocument = _documents.GetHostDocument(linkedDocument);

        return (hostDocument, CreateLinkReferences(references, linkedDocument, hostDocument));
    }

    private static IReadOnlyList<Reference> CreateLinkReferences(IReadOnlyList<Reference> references, Document linkedDocument, Document document)
    {
        using var collector = new FilteredElementCollector(document);
        var links = collector
            .OfClass(typeof(RevitLinkInstance))
            .Cast<RevitLinkInstance>()
            .Where(link => link.GetLinkDocument() is { } linkDocument && linkDocument.Equals(linkedDocument))
            .ToList();

        return [..references.SelectMany(reference => links.Select(reference.CreateLinkReference))];
    }
#endif
}
