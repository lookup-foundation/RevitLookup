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
internal sealed class EmulatedEvents : IEvents
{
    private const string DocumentChanged = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";
    private const string DocumentClosed = "Autodesk.Revit.ApplicationServices.Application.DocumentClosed";
    private const string DocumentOpened = "Autodesk.Revit.ApplicationServices.Application.DocumentOpened";
    private const string SelectionChanged = "Autodesk.Revit.UI.UIApplication.SelectionChanged";

    private static readonly string[] EventSources = ["Autodesk.Revit.ApplicationServices.Application", "Autodesk.Revit.UI.UIApplication", "Autodesk.Revit.DB.Document"];

    private readonly string[] _names;
    private readonly OpenObjects _objects;
    private readonly EmulatedRevit _revit;
    private readonly EmulatedSelection _selection;
    private readonly TimeProvider _timeProvider;
    private bool _isDocumentOpen;
    private int _lastEventNumber;
    private HashSet<string> _subscriptions = [];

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
        objects.Cleared += (_, _) => _subscriptions = [];
    }

    /// <inheritdoc />
    public event EventHandler<RecordedEvent>? Raised;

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

        _subscriptions = request.Names.ToHashSet();

        return Task.CompletedTask;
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
        Raise(DocumentChanged, "Autodesk.Revit.DB.Events.DocumentChangedEventArgs", memberName => memberName switch
        {
            "GetTransactionNames" => transaction.Name,
            "GetAddedElementIds" => EmptyCollection,
            "GetModifiedElementIds" => Collection(transaction.ModifiedElements),
            "GetDeletedElementIds" => Collection(transaction.DeletedElements.Select(static element => new SampleObject("Autodesk.Revit.DB.ElementId", element.Key)).ToArray()),
            "Operation" => Enumeration("TransactionCommitted"),
            "GetDocument" => GetDocument(),
            _ => null
        }, transaction);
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

    private void Raise(string name, string argumentsType, Func<string, SampleValue?> values, ModelTransaction? transaction = null)
    {
        if (!_subscriptions.Contains(name))
        {
            return;
        }

        var raisedAt = _timeProvider.GetUtcNow();
        var arguments = new SampleObject(argumentsType, argumentsType[(argumentsType.LastIndexOf('.') + 1)..])
        {
            Description = transaction is null ? raisedAt.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) : GetDescription(transaction),
            Values = values
        };

        Raised?.Invoke(this, new RecordedEvent
        {
            Name = name,
            RaisedAt = raisedAt,
            ObjectId = _objects.Open(arguments, $"Events[{++_lastEventNumber}]", owner: null).Id,
            CalledFrom = transaction?.CalledFrom
        });
    }

    private SampleValue? GetDocument()
    {
        return _revit.Session.Document is { } document ? document : NullObject;
    }

    private static string GetDescription(ModelTransaction transaction)
    {
        return transaction.DeletedElements.Count > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {transaction.DeletedElements.Count:N0} deleted")
            : string.Create(CultureInfo.InvariantCulture, $"{transaction.Name}: {transaction.ModifiedElements.Count:N0} modified");
    }
}
