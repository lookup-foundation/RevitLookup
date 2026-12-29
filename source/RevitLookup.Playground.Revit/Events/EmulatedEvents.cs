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
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;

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

    private static readonly Type[] SenderTypes = [typeof(UIApplication), typeof(Application), typeof(Document)];

    /// <summary>
    ///     The first versions of Revit with the events that Revit 2021 doesn't have.
    /// </summary>
    private static readonly FrozenDictionary<string, int> FirstVersions = new Dictionary<string, int>
    {
        [SelectionChanged] = 2023,
        ["Autodesk.Revit.UI.UIApplication.ThemeChanged"] = 2024,
        ["Autodesk.Revit.UI.UIApplication.MacroUpdated"] = 2025
    }.ToFrozenDictionary();

    private readonly OpenObjects<Document> _objects;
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
    public EmulatedEvents(EmulatedRevit revit, EmulatedSelection selection, OpenObjects<Document> objects, TimeProvider timeProvider)
    {
        _revit = revit;
        _selection = selection;
        _objects = objects;
        _timeProvider = timeProvider;
        _isDocumentOpen = revit.IsDocumentOpen;
        ArgumentTypes = new OrderedDictionary<string, Type>(SenderTypes
            .SelectMany(RevitEvent.GetEvents)
            .Where(revitEvent => FirstVersions.GetValueOrDefault(revitEvent.Name) <= revit.Session.RevitVersion)
            .Select(static revitEvent => KeyValuePair.Create(revitEvent.Name, revitEvent.Declaration.EventHandlerType!.GenericTypeArguments[0])));

        revit.StateChanged += OnRevitStateChanged;
        revit.TransactionCommitted += OnRevitTransactionCommitted;
        selection.Changed += OnSelectionChanged;
    }

    /// <inheritdoc />
    public event EventHandler<RecordedEvent>? Raised;

    /// <summary>
    ///     Gets the full names of the events with the classes of their arguments, in the order of the Revit API.
    /// </summary>
    public IReadOnlyDictionary<string, Type> ArgumentTypes { get; }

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

        var arguments = (RevitAPIEventArgs)Activator.CreateInstance(ArgumentTypes[emulatedEvent.Name])!;
        arguments.m_proxy = new EventValues(memberName => emulatedEvent.Values(memberName) ?? GetStateValue(emulatedEvent, memberName));

        Raised?.Invoke(this, new RecordedEvent
        {
            Name = emulatedEvent.Name,
            RaisedAt = _timeProvider.GetUtcNow(),
            ObjectId = _objects.Registry.Add(new InspectedSource<Document>(arguments, _objects.Model.FindEventDocument(arguments), emulatedEvent.ShortName)),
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
                "Status" => isCanceled ? RevitAPIEventStatus.Cancelled : RevitAPIEventStatus.Succeeded,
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
        Raise(new EmulatedEvent(FileExported) { Values = memberName => memberName is "Status" ? hasFailed ? RevitAPIEventStatus.Failed : RevitAPIEventStatus.Succeeded : GetExportValue(memberName) });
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
            Raise(new EmulatedEvent(DocumentClosed) { Values = static memberName => memberName is "DocumentId" ? 1 : null });
        }
    }

    private void OnRevitTransactionCommitted(object? sender, ModelTransaction transaction)
    {
        Raise(new EmulatedEvent(FailuresProcessing)
        {
            CalledFrom = transaction.CalledFrom,
            Values = static memberName => memberName is "GetProcessingResult" ? FailureProcessingResult.Continue : null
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
                "GetSelectedElements" => selectedElements.Select(static element => element.ObjectId),
                "GetReferences" => selectedElements.Select(static element => new Reference(element.Object)),
                "GetDocument" => GetDocument(),
                _ => null
            }
        });
    }

    private static object? GetStateValue(EmulatedEvent emulatedEvent, string memberName)
    {
        return memberName switch
        {
            "Cancellable" => EmulatedEvent.IsCancellable(emulatedEvent.Name),
            "Status" => RevitAPIEventStatus.Succeeded,
            _ => null
        };
    }

    private Document? GetDocument()
    {
        return _revit.Session.Document?.Object;
    }

    private object? GetExportValue(string memberName)
    {
        return memberName switch
        {
            "Format" => ImportExportFileFormat.DWG,
            "Path" => @"C:\Projects\Export\Level 1.dwg",
            "Document" => GetDocument(),
            _ => null
        };
    }
}
