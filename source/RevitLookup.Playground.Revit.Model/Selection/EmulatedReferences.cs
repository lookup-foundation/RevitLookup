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

using Microsoft.Extensions.Hosting;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Selection;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Selection;

/// <summary>
///     Represents the selection in the window of the emulated Revit.
/// </summary>
/// <param name="session">The session with the selected objects.</param>
/// <param name="person">The person who picks an object.</param>
/// <param name="paths">The paths of the objects.</param>
internal sealed class EmulatedReferences(SampleSession session, EmulatedSelection person, ObjectPaths<Document> paths) : IRevitSelection<Document>, IHostedService
{
    /// <inheritdoc />
    public event EventHandler<SelectionChangedEventArgs<Document>>? Changed;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        session.SelectionChanged += OnSessionSelectionChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        session.SelectionChanged -= OnSessionSelectionChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public SelectedReferences<Document>? GetSelection(Document document)
    {
        return document.IsLinked ? null : new SelectedReferences<Document>(document, document.m_proxy.Selection);
    }

    /// <inheritdoc />
    public InspectedSource<Document>? FindObject(Document document, object reference)
    {
        var (element, geometry, _, point) = ((Reference)reference).m_proxy;

        if (element.IsDeleted)
        {
            return null;
        }

        var elementPath = paths.GetStart(element.Object)!;
        (object Value, string Path) source = (geometry, point) switch
        {
            ({ } value, _) => (value, $"{elementPath}.{nameof(Element.GetGeometryObjectFromReference)}()"),
            (_, { } value) => (value, $"{elementPath}.{nameof(Reference.GlobalPoint)}"),
            _ => (element.Object, elementPath)
        };

        return new InspectedSource<Document>(source.Value, element.Document.Object, source.Path);
    }

    /// <inheritdoc />
    /// <remarks>Each linked document has one link, and its elements are selected in the document that a person opened.</remarks>
    public SelectedReferences<Document>? FindReferences(InspectedSource<Document> source)
    {
        if (source.Document?.m_proxy is not { } document || GetReferences(source.Value) is not { Count: > 0 } references)
        {
            return null;
        }

        return new SelectedReferences<Document>(document.Host.Object, [..references.Cast<Reference>().Select(reference => new Reference(reference.m_proxy.Element, reference.m_proxy.Geometry, document.HostLink))]);
    }

    /// <inheritdoc />
    public IReadOnlyList<object>? GetReferences(object value)
    {
        if (value is Element element)
        {
            return [new Reference(element)];
        }

        if (!EmulatedSession.GetCapabilities(session.RevitVersion).Contains(RevitCapability.GeometrySelection))
        {
            return null;
        }

        return value switch
        {
            Reference reference => [reference],
            Curve curve => curve.Reference is { } reference ? [reference] : [],
            Edge edge => [edge.Reference],
            Face face => [face.Reference],
            Solid solid => [..solid.Faces.Cast<Face>().Select(static face => face.Reference)],
            _ => null
        };
    }

    /// <inheritdoc />
    public bool CanShow(InspectedSource<Document> source)
    {
        return source is { Document.IsLinked: false, Value: not ElementType };
    }

    /// <inheritdoc />
    public void Select(SelectedReferences<Document> selection)
    {
        session.Select(selection.Document.m_proxy, [..selection.References.Cast<Reference>()]);
    }

    /// <inheritdoc />
    public void Show(SelectedReferences<Document> selection)
    {
        Select(selection);
    }

    /// <inheritdoc />
    public InspectedSource<Document>? Pick(PickKind kind)
    {
        var document = session.ActiveDocument?.Object ?? throw new ContractException(new DocumentClosedError());

        return person.Pick(kind) is { } reference ? FindObject(document, reference) : null;
    }

    private void OnSessionSelectionChanged(object? sender, SampleDocument document)
    {
        Changed?.Invoke(this, new SelectionChangedEventArgs<Document>(new SelectedReferences<Document>(document.Object, document.Selection)));
    }
}
