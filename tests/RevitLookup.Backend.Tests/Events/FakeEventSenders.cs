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

using RevitLookup.Backend.Events;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Events;

/// <summary>
///     Represents an application with documents, which raise events without Revit.
/// </summary>
/// <param name="model">The model with the open documents.</param>
internal sealed class FakeEventSenders(FakeRevitModel model) : IRevitEventSenders
{
    private bool _isStopped;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <summary>
    ///     Gets the application.
    /// </summary>
    public SampleApplication Application { get; } = new();

    /// <summary>
    ///     Gets a value indicating whether a client waits for a change of the senders.
    /// </summary>
    public bool HasChangedHandler => Changed is not null;

    /// <inheritdoc />
    public IReadOnlyList<RevitEvent> Events { get; } = [..RevitEvent.GetEvents(typeof(SampleApplication)), ..RevitEvent.GetEvents(typeof(SampleDocument))];

    /// <inheritdoc />
    public IReadOnlyList<object> Current => _isStopped ? [] : [Application, ..model.OpenDocuments];

    /// <summary>
    ///     Opens a document as a person does in Revit.
    /// </summary>
    /// <param name="id">The identifier of the document.</param>
    /// <returns>The document.</returns>
    public SampleDocument OpenDocument(string id)
    {
        var document = model.OpenDocument(id);
        Changed?.Invoke(this, EventArgs.Empty);

        return document;
    }

    /// <summary>
    ///     Closes a document as a person does in Revit.
    /// </summary>
    /// <param name="document">The document.</param>
    public void CloseDocument(SampleDocument document)
    {
        model.CloseDocument(document);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Ends the session of Revit.
    /// </summary>
    public void Stop()
    {
        _isStopped = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
///     Represents an application with events.
/// </summary>
internal sealed class SampleApplication
{
    /// <summary>
    ///     An event that is raised after a transaction.
    /// </summary>
    public event EventHandler<SampleEventArgs>? DocumentChanged;

    /// <summary>
    ///     An event that is raised when the application is idle.
    /// </summary>
    public event EventHandler<EventArgs>? Idling;

    /// <summary>
    ///     Gets the number of the handlers of both events.
    /// </summary>
    internal int HandlerCount => (DocumentChanged?.GetInvocationList().Length ?? 0) + (Idling?.GetInvocationList().Length ?? 0);

    /// <summary>
    ///     Commits a transaction.
    /// </summary>
    /// <param name="document">The changed document.</param>
    /// <returns>The arguments of the event.</returns>
    internal SampleEventArgs Commit(SampleDocument document)
    {
        var eventArgs = new SampleEventArgs(document);
        DocumentChanged?.Invoke(this, eventArgs);

        return eventArgs;
    }

    /// <summary>
    ///     Becomes idle.
    /// </summary>
    internal void Idle()
    {
        Idling?.Invoke(this, EventArgs.Empty);
    }
}
