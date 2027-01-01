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
using Microsoft.Extensions.Hosting;
using RevitLookup.Backend.Events;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Events;

/// <summary>
///     Raises the events of the emulated Revit.
/// </summary>
internal sealed class EmulatedEvents : IRevitEventSenders, IEventCallerFinder, IHostedService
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
        [SelectionChanged] = RevitFeatures.SelectionEvent,
        ["Autodesk.Revit.UI.UIApplication.ThemeChanged"] = RevitFeatures.Theme
    }.ToFrozenDictionary();

    private readonly EmulatedRevit _revit;
    private string? _caller;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedEvents" /> class.
    /// </summary>
    /// <param name="revit">The Revit that raises the events.</param>
    public EmulatedEvents(EmulatedRevit revit)
    {
        _revit = revit;
        Events = [.. SenderTypes.SelectMany(RevitEvent.GetEvents).Where(revitEvent => FirstVersions.GetValueOrDefault(revitEvent.Name) <= revit.Session.RevitVersion)];
        ArgumentTypes = new OrderedDictionary<string, Type>(Events.Select(static revitEvent => KeyValuePair.Create(revitEvent.Name, revitEvent.Declaration.EventHandlerType!.GenericTypeArguments[0])));
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<RevitEvent> Events { get; }

    /// <inheritdoc />
    public IReadOnlyList<object> Current => [_revit.Session.UiApplication, _revit.Session.Application, .. _revit.Session.Documents.Select(static document => document.Object)];

    /// <summary>
    ///     Gets the full names of the events with the classes of their arguments, in the order of the Revit API.
    /// </summary>
    public IReadOnlyDictionary<string, Type> ArgumentTypes { get; }

    /// <summary>
    ///     Gets the names of the events that the clients receive.
    /// </summary>
    public IReadOnlySet<string> SubscribedNames => _revit.Run(() => ArgumentTypes.Keys.Where(name => FindHandlers(name).Handlers?.GetInvocationList().Any(static handler => handler.Target is EventSubscription) is true).ToFrozenSet());

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _revit.StateChanged += OnRevitStateChanged;
        _revit.Session.DocumentOpened += OnSessionDocumentOpened;
        _revit.Session.DocumentClosed += OnSessionDocumentClosed;
        _revit.Session.FailuresProcessing += OnSessionFailuresProcessing;
        _revit.Session.TransactionCommitted += OnSessionTransactionCommitted;
        _revit.Session.SelectionChanged += OnSessionSelectionChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _revit.StateChanged -= OnRevitStateChanged;
        _revit.Session.DocumentOpened -= OnSessionDocumentOpened;
        _revit.Session.DocumentClosed -= OnSessionDocumentClosed;
        _revit.Session.FailuresProcessing -= OnSessionFailuresProcessing;
        _revit.Session.TransactionCommitted -= OnSessionTransactionCommitted;
        _revit.Session.SelectionChanged -= OnSessionSelectionChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public string? FindCaller()
    {
        return _caller;
    }

    /// <summary>
    ///     Raises an event if it has a handler.
    /// </summary>
    /// <param name="emulatedEvent">The event.</param>
    public void Raise(EmulatedEvent emulatedEvent)
    {
        _revit.Run(() =>
        {
            var (sender, handlers) = FindHandlers(emulatedEvent.Name);

            if (handlers is not null)
            {
                var arguments = (RevitAPIEventArgs)Activator.CreateInstance(handlers.GetType().GenericTypeArguments[0])!;
                var document = _revit.Session.ActiveDocument?.Object;
                arguments.m_proxy = new EventValues(memberName => emulatedEvent.Values(memberName) ?? GetStateValue(emulatedEvent, document, memberName));
                _caller = emulatedEvent.CalledFrom;
                handlers.DynamicInvoke(sender, arguments);
            }

            return handlers;
        });
    }

    /// <summary>
    ///     Raises the events before and after the save of the document.
    /// </summary>
    /// <param name="isCanceled"><see langword="true" /> if another add-in cancels the save; otherwise, <see langword="false" />.</param>
    public void SaveDocument(bool isCanceled)
    {
        Raise(new EmulatedEvent(DocumentSaving) { Values = memberName => memberName is "IsCancelled" ? isCanceled : null });
        Raise(new EmulatedEvent(DocumentSaved) { Values = memberName => memberName is "Status" && isCanceled ? RevitAPIEventStatus.Cancelled : null });
    }

    /// <summary>
    ///     Raises the events before and after the export of a view.
    /// </summary>
    /// <param name="hasFailed"><see langword="true" /> if Revit can't write the file; otherwise, <see langword="false" />.</param>
    public void ExportView(bool hasFailed)
    {
        Raise(new EmulatedEvent(FileExporting) { Values = GetExportValue });
        Raise(new EmulatedEvent(FileExported) { Values = memberName => memberName is "Status" && hasFailed ? RevitAPIEventStatus.Failed : GetExportValue(memberName) });
    }

    private (object? Sender, Delegate? Handlers) FindHandlers(string name)
    {
        var session = _revit.Session;
        var shortName = EmulatedEvent.GetShortName(name);

        return name switch
        {
            _ when name.StartsWith($"{typeof(Document).FullName}.", StringComparison.Ordinal) => (session.ActiveDocument?.Object, session.ActiveDocument?.Handlers[shortName]),
            _ when name.StartsWith($"{typeof(UIApplication).FullName}.", StringComparison.Ordinal) => (session.UiApplication, session.Handlers[shortName]),
            _ => (session.Application, session.Handlers[shortName])
        };
    }

    private void OnRevitStateChanged(object? sender, EventArgs eventArgs)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnSessionDocumentOpened(object? sender, EventArgs eventArgs)
    {
        Raise(new EmulatedEvent(DocumentOpened));
    }

    private void OnSessionDocumentClosed(object? sender, EventArgs eventArgs)
    {
        Raise(new EmulatedEvent(DocumentClosed) { Values = static memberName => memberName is "DocumentId" ? 1 : null });
    }

    private void OnSessionTransactionCommitted(object? sender, TransactionCommittedEventArgs eventArgs)
    {
        Raise(EmulatedEvent.CreateDocumentChanged(eventArgs.Transaction));
    }

    private void OnSessionFailuresProcessing(object? sender, SampleTransactionEventArgs eventArgs)
    {
        var transaction = eventArgs.Transaction;
        Raise(new EmulatedEvent(FailuresProcessing)
        {
            CalledFrom = transaction.CalledFrom,
            Values = memberName => memberName is "GetFailuresAccessor" ? new FailuresAccessor(transaction) : null
        });
    }

    private void OnSessionSelectionChanged(object? sender, SampleDocumentEventArgs eventArgs)
    {
        var document = eventArgs.Document;
        var references = document.Selection;
        Raise(new EmulatedEvent(SelectionChanged)
        {
            Values = memberName => memberName switch
            {
                "GetSelectedElements" => references.Select(static reference => reference.ElementId).Distinct(),
                "GetReferences" => references,
                "GetDocument" => document.Object,
                _ => null
            }
        });
    }

    private static object? GetStateValue(EmulatedEvent emulatedEvent, Document? document, string memberName)
    {
        return memberName switch
        {
            "Cancellable" => EmulatedEvent.IsCancellable(emulatedEvent.Name),
            "Status" => RevitAPIEventStatus.Succeeded,
            "Document" => document,
            _ => null
        };
    }

    private static object? GetExportValue(string memberName)
    {
        return memberName switch
        {
            "Format" => ImportExportFileFormat.DWG,
            "Path" => @"C:\Projects\Export\Level 1.dwg",
            _ => null
        };
    }
}
