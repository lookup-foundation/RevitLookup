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
using System.Globalization;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Selection;
using RevitLookup.Playground.Sessions;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Events;

/// <summary>
///     Records the events of the emulated Revit.
/// </summary>
internal sealed class EmulatedEvents : IEvents, IDisposable
{
    private const string DocumentChanged = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";
    private const string DocumentClosed = "Autodesk.Revit.ApplicationServices.Application.DocumentClosed";
    private const string DocumentOpened = "Autodesk.Revit.ApplicationServices.Application.DocumentOpened";
    private const string DocumentSaved = "Autodesk.Revit.ApplicationServices.Application.DocumentSaved";
    private const string DocumentSaving = "Autodesk.Revit.ApplicationServices.Application.DocumentSaving";
    private const string FailuresProcessing = "Autodesk.Revit.ApplicationServices.Application.FailuresProcessing";
    private const string FileExported = "Autodesk.Revit.ApplicationServices.Application.FileExported";
    private const string FileExporting = "Autodesk.Revit.ApplicationServices.Application.FileExporting";
    private const string Idling = "Autodesk.Revit.UI.UIApplication.Idling";
    private const string SelectionChanged = "Autodesk.Revit.UI.UIApplication.SelectionChanged";

    private static readonly string[] EventSources = ["Autodesk.Revit.UI.UIApplication", "Autodesk.Revit.ApplicationServices.Application", "Autodesk.Revit.DB.Document"];

    private readonly string[] _names;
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
        _names = EventSources
            .SelectMany(source => revit.Catalog.GetHierarchy(source).SelectMany(static type => type.Members).Where(static member => member.Kind is MemberKind.Event).Select(member => $"{source}.{member.Name}"))
            .ToArray();

        revit.StateChanged += OnRevitStateChanged;
        revit.TransactionCommitted += OnRevitTransactionCommitted;
        selection.Changed += OnSelectionChanged;
    }

    /// <inheritdoc />
    public event EventHandler<RecordedEvent>? Raised;

    /// <summary>
    ///     Gets the names of the events that the client receives.
    /// </summary>
    public IReadOnlySet<string> SubscribedNames { get; private set; } = FrozenSet<string>.Empty;

    /// <inheritdoc />
    public Task<GetEventNamesResult> GetNamesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetEventNamesResult { Names = _names });
    }

    /// <inheritdoc />
    public Task SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken)
    {
        if (request.Names.FirstOrDefault(name => !_names.Contains(name)) is { } missingName)
        {
            throw new ContractException(new NotFoundError { MissingPart = missingName });
        }

        SubscribedNames = request.Names.ToFrozenSet();

        return Task.CompletedTask;
    }

    /// <summary>
    ///     Raises the event that Revit repeats while no command is active.
    /// </summary>
    /// <param name="count">The number of the events.</param>
    public void Idle(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Raise(Idling, "Autodesk.Revit.UI.Events.IdlingEventArgs", static _ => null);
        }
    }

    /// <summary>
    ///     Raises the events before and after the save of the document.
    /// </summary>
    /// <param name="isCanceled"><see langword="true" /> if another add-in cancels the save; otherwise, <see langword="false" />.</param>
    public void SaveDocument(bool isCanceled)
    {
        Raise(DocumentSaving, "Autodesk.Revit.DB.Events.DocumentSavingEventArgs", memberName => memberName switch
        {
            "Cancellable" => true,
            "IsCancelled" => isCanceled,
            "Document" => GetDocument(),
            _ => null
        });
        Raise(DocumentSaved, "Autodesk.Revit.DB.Events.DocumentSavedEventArgs", memberName => memberName switch
        {
            "Status" => Enumeration(isCanceled ? "Cancelled" : "Succeeded"),
            "Document" => GetDocument(),
            _ => null
        });
    }

    /// <summary>
    ///     Raises the events before and after the export of a view.
    /// </summary>
    /// <param name="hasFailed"><see langword="true" /> if Revit can't write the file; otherwise, <see langword="false" />.</param>
    public void ExportView(bool hasFailed)
    {
        Raise(FileExporting, "Autodesk.Revit.DB.Events.FileExportingEventArgs", memberName => memberName is "Cancellable" ? (SampleValue)true : GetExportValue(memberName));
        Raise(FileExported, "Autodesk.Revit.DB.Events.FileExportedEventArgs", memberName => memberName is "Status" ? Enumeration(hasFailed ? "Failed" : "Succeeded") : GetExportValue(memberName));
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
            Raise(DocumentOpened, "Autodesk.Revit.DB.Events.DocumentOpenedEventArgs", memberName => memberName switch
            {
                "Document" => GetDocument(),
                "Status" => Enumeration("Succeeded"),
                _ => null
            });
        }
        else
        {
            Raise(DocumentClosed, "Autodesk.Revit.DB.Events.DocumentClosedEventArgs", static memberName => memberName switch
            {
                "DocumentId" => 1,
                "Status" => Enumeration("Succeeded"),
                _ => default(SampleValue?)
            });
        }
    }

    private void OnRevitTransactionCommitted(object? sender, ModelTransaction transaction)
    {
        Raise(FailuresProcessing, "Autodesk.Revit.DB.Events.FailuresProcessingEventArgs", static memberName => memberName is "GetProcessingResult" ? Enumeration("Continue") : default(SampleValue?), calledFrom: transaction.CalledFrom);
        Raise(DocumentChanged, "Autodesk.Revit.DB.Events.DocumentChangedEventArgs", memberName => memberName switch
        {
            "GetTransactionNames" => transaction.Name,
            "GetAddedElementIds" => EmptyCollection,
            "GetModifiedElementIds" => Collection(transaction.ModifiedElements),
            "GetDeletedElementIds" => Collection(transaction.DeletedElements.Select(static element => new SampleObject("Autodesk.Revit.DB.ElementId", element.Key)).ToArray()),
            "Operation" => Enumeration("TransactionCommitted"),
            "GetDocument" => GetDocument(),
            _ => null
        }, GetDescription(transaction), transaction.CalledFrom);
    }

    private void OnSelectionChanged(object? sender, SelectionState state)
    {
        // Revit has the event since the version 2023
        if (!_names.Contains(SelectionChanged))
        {
            return;
        }

        var selectedElements = _selection.SelectedElements;
        Raise(SelectionChanged, "Autodesk.Revit.UI.Events.SelectionChangedEventArgs", memberName => memberName switch
        {
            "GetSelectedElements" => Collection(selectedElements),
            "GetDocument" => GetDocument(),
            _ => null
        });
    }

    private void Raise(string name, string argumentsType, Func<string, SampleValue?> values, string? description = null, string? calledFrom = null)
    {
        if (!SubscribedNames.Contains(name))
        {
            return;
        }

        var document = (values("Document") ?? values("GetDocument")) is SampleDocument sampleDocument ? sampleDocument : null;
        var arguments = new SampleObject(argumentsType, argumentsType[(argumentsType.LastIndexOf('.') + 1)..])
        {
            Description = description,
            Values = values
        };

        Raised?.Invoke(this, new RecordedEvent
        {
            Name = name,
            RaisedAt = _timeProvider.GetUtcNow(),
            ObjectId = _objects.OpenEvent(arguments, name[(name.LastIndexOf('.') + 1)..], document).Id,
            CalledFrom = calledFrom
        });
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

    private static string GetDescription(ModelTransaction transaction)
    {
        return transaction.DeletedElements.Count > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {transaction.DeletedElements.Count:N0} deleted")
            : string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {transaction.ModifiedElements.Count:N0} modified");
    }
}
