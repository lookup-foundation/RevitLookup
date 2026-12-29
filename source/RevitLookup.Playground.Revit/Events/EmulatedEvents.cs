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

using System.Collections.Frozen;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.RevitApi;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Events;

/// <summary>
///     Records the events of the emulated Revit.
/// </summary>
internal sealed class EmulatedEvents : IEvents, IDisposable
{
    private const string DocumentClosed = "Autodesk.Revit.ApplicationServices.Application.DocumentClosed";
    private const string DocumentOpened = "Autodesk.Revit.ApplicationServices.Application.DocumentOpened";
    private const string DocumentSaved = "Autodesk.Revit.ApplicationServices.Application.DocumentSaved";
    private const string DocumentSaving = "Autodesk.Revit.ApplicationServices.Application.DocumentSaving";
    private const string FailuresProcessing = "Autodesk.Revit.ApplicationServices.Application.FailuresProcessing";
    private const string FileExported = "Autodesk.Revit.ApplicationServices.Application.FileExported";
    private const string FileExporting = "Autodesk.Revit.ApplicationServices.Application.FileExporting";
    private const string SelectionChanged = "Autodesk.Revit.UI.UIApplication.SelectionChanged";

    private static readonly string[] EventSources = ["Autodesk.Revit.UI.UIApplication", "Autodesk.Revit.ApplicationServices.Application", "Autodesk.Revit.DB.Document"];

    private readonly OpenObjects _objects;
    private readonly EmulatedRevit _revit;
    private readonly EmulatedSelection _selection;
    private readonly TimeProvider _timeProvider;
    private bool _isDocumentOpen;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedEvents" /> class.
    /// </summary>
    /// <param name="revit">The Revit that raises the events.</param>
    /// <param name="selection">The selection in Revit.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="timeProvider">The clock of the events.</param>
    public EmulatedEvents(EmulatedRevit revit, EmulatedSelection selection, OpenObjects objects, TimeProvider timeProvider)
    {
        _revit = revit;
        _selection = selection;
        _objects = objects;
        _timeProvider = timeProvider;
        _isDocumentOpen = revit.IsDocumentOpen;
        ArgumentTypes = new OrderedDictionary<string, string>(ReadArgumentTypes(revit.Catalog));

        revit.StateChanged += OnRevitStateChanged;
        revit.TransactionCommitted += OnRevitTransactionCommitted;
        selection.Changed += OnSelectionChanged;
    }

    /// <inheritdoc />
    public event EventHandler<RecordedEvent>? Raised;

    /// <summary>
    ///     Gets the full names of the events with the full names of their arguments, in the order of the Revit API.
    /// </summary>
    public IReadOnlyDictionary<string, string> ArgumentTypes { get; }

    /// <summary>
    ///     Gets the names of the events that the client receives.
    /// </summary>
    public IReadOnlySet<string> SubscribedNames { get; private set; } = FrozenSet<string>.Empty;

    /// <inheritdoc />
    public Task<GetEventNamesResult> GetNamesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetEventNamesResult { Names = [.. ArgumentTypes.Keys] });
    }

    /// <inheritdoc />
    public Task SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken)
    {
        if (request.Names.FirstOrDefault(name => !ArgumentTypes.ContainsKey(name)) is { } missingName)
        {
            throw new ContractException(new NotFoundError { MissingPart = missingName });
        }

        SubscribedNames = request.Names.ToFrozenSet();

        return Task.CompletedTask;
    }

    /// <summary>
    ///     Raises an event if the client subscribed to it.
    /// </summary>
    /// <param name="emulatedEvent">The event.</param>
    public void Raise(EmulatedEvent emulatedEvent)
    {
        if (!SubscribedNames.Contains(emulatedEvent.Name))
        {
            return;
        }

        var argumentsType = ArgumentTypes[emulatedEvent.Name];
        var document = (emulatedEvent.Values("Document") ?? emulatedEvent.Values("GetDocument")) is SampleDocument sampleDocument ? sampleDocument : null;
        var arguments = new SampleObject(argumentsType, argumentsType[(argumentsType.LastIndexOf('.') + 1)..])
        {
            Description = emulatedEvent.Description,
            Values = memberName => emulatedEvent.Values(memberName) ?? GetStateValue(emulatedEvent, memberName)
        };

        Raised?.Invoke(this, new RecordedEvent
        {
            Name = emulatedEvent.Name,
            RaisedAt = _timeProvider.GetUtcNow(),
            ObjectId = _objects.OpenEvent(arguments, emulatedEvent.ShortName, document).Id,
            CalledFrom = emulatedEvent.CalledFrom
        });
    }

    /// <summary>
    ///     Raises the events before and after the save of the document.
    /// </summary>
    /// <param name="isCanceled"><see langword="true" /> if another add-in cancels the save; otherwise, <see langword="false" />.</param>
    public void SaveDocument(bool isCanceled)
    {
        Raise(new EmulatedEvent(DocumentSaving)
        {
            Values = memberName => memberName switch
            {
                "IsCancelled" => isCanceled,
                "Document" => GetDocument(),
                _ => null
            }
        });
        Raise(new EmulatedEvent(DocumentSaved)
        {
            Values = memberName => memberName switch
            {
                "Status" => Enumeration(isCanceled ? "Cancelled" : "Succeeded"),
                "Document" => GetDocument(),
                _ => null
            }
        });
    }

    /// <summary>
    ///     Raises the events before and after the export of a view.
    /// </summary>
    /// <param name="hasFailed"><see langword="true" /> if Revit can't write the file; otherwise, <see langword="false" />.</param>
    public void ExportView(bool hasFailed)
    {
        Raise(new EmulatedEvent(FileExporting) { Values = GetExportValue });
        Raise(new EmulatedEvent(FileExported) { Values = memberName => memberName is "Status" ? Enumeration(hasFailed ? "Failed" : "Succeeded") : GetExportValue(memberName) });
    }

    /// <inheritdoc />
    /// <remarks>The end of a connection removes its subscription. The next client can subscribe again.</remarks>
    public void Dispose()
    {
        SubscribedNames = FrozenSet<string>.Empty;
    }

    private void OnRevitStateChanged(object? sender, EventArgs eventArgs)
    {
        if (_revit.IsDocumentOpen == _isDocumentOpen)
        {
            return;
        }

        _isDocumentOpen = _revit.IsDocumentOpen;

        if (_isDocumentOpen)
        {
            Raise(new EmulatedEvent(DocumentOpened) { Values = memberName => memberName is "Document" ? GetDocument() : null });
        }
        else
        {
            Raise(new EmulatedEvent(DocumentClosed) { Values = static memberName => memberName is "DocumentId" ? 1 : default(SampleValue?) });
        }
    }

    private void OnRevitTransactionCommitted(object? sender, ModelTransaction transaction)
    {
        Raise(new EmulatedEvent(FailuresProcessing)
        {
            CalledFrom = transaction.CalledFrom,
            Values = static memberName => memberName is "GetProcessingResult" ? Enumeration("Continue") : default(SampleValue?)
        });
        Raise(EmulatedEvent.CreateDocumentChanged(transaction, _revit.Session.Document));
    }

    private void OnSelectionChanged(object? sender, SelectionState state)
    {
        var selectedElements = _selection.SelectedElements;
        Raise(new EmulatedEvent(SelectionChanged)
        {
            Values = memberName => memberName switch
            {
                "GetSelectedElements" => Collection(selectedElements),
                "GetDocument" => GetDocument(),
                _ => null
            }
        });
    }

    private static IEnumerable<KeyValuePair<string, string>> ReadArgumentTypes(ApiCatalog catalog)
    {
        foreach (var source in EventSources)
        {
            foreach (var member in catalog.GetHierarchy(source).SelectMany(static type => type.Members))
            {
                // For example, System.EventHandler`1[Autodesk.Revit.UI.Events.IdlingEventArgs]
                if (member is { Kind: MemberKind.Event, IsPrivate: false, ReturnType: { } handlerType })
                {
                    yield return KeyValuePair.Create($"{source}.{member.Name}", handlerType[(handlerType.IndexOf('[') + 1)..^1]);
                }
            }
        }
    }

    /// <summary>
    ///     Returns the value of a member that describes the state of an event.
    /// </summary>
    /// <returns>The value for an action that succeeded, or <see langword="null" /> for any other member.</returns>
    private static SampleValue? GetStateValue(EmulatedEvent emulatedEvent, string memberName)
    {
        return memberName switch
        {
            "Cancellable" => EmulatedEvent.IsCancellable(emulatedEvent.Name),
            "IsCancelled" => false,
            "Status" => Enumeration("Succeeded"),
            "GetReferences" when emulatedEvent.Values("GetSelectedElements") is SampleCollection elements => Collection(elements.GetItems().OfType<SampleElement>().Select(static element => GeometryValues.CreateReference(element, "REFERENCE_TYPE_NONE")).ToArray()),
            _ => default(SampleValue?)
        };
    }

    private SampleValue? GetDocument()
    {
        return _revit.Session.Document is { } document ? document : NullObject;
    }

    private SampleValue? GetExportValue(string memberName)
    {
        return memberName switch
        {
            "Format" => Enumeration("DWG"),
            "Path" => File(@"C:\Projects\Export\Level 1.dwg"),
            "Document" => GetDocument(),
            _ => null
        };
    }
}
