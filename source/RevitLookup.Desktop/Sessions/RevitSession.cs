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

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Threading.Channels;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Represents the connected Revit: its version, its capabilities, its current state, and the selection of each document.
/// </summary>
/// <remarks>The connection fills the session before the application starts.</remarks>
internal sealed class RevitSession
{
    private readonly ConcurrentDictionary<string, IReadOnlyList<string>> _selections = [];
    private readonly Channel<WindowRequest> _windowRequests = System.Threading.Channels.Channel.CreateUnbounded<WindowRequest>();

    /// <summary>
    ///     The identifiers of the documents that a state contained, including the closed ones.
    /// </summary>
    private ImmutableHashSet<string> _knownDocumentIds = [];

    private InitializeResult? _revit;
    private SessionState? _state;

    /// <summary>
    ///     An event that is raised when a document opens or closes, when Revit starts or stops processing the requests, and when the theme of Revit or the background of the views changes.
    /// </summary>
    /// <remarks>The thread of the connection raises the event.</remarks>
    public event EventHandler? StateChanged;

    /// <summary>
    ///     An event that is raised when the selection in a document changes.
    /// </summary>
    /// <remarks>The thread of the connection raises the event. The argument is the identifier of the document.</remarks>
    public event EventHandler<string>? SelectionChanged;

    /// <summary>
    ///     An event that is raised after a transaction, an undo, or a redo changes a document.
    /// </summary>
    /// <remarks>The thread of the connection raises the event.</remarks>
    public event EventHandler? ModelChanged;

    /// <summary>
    ///     An event that is raised when the units of an open document change.
    /// </summary>
    /// <remarks>The thread of the connection raises the event.</remarks>
    public event EventHandler? UnitsChanged;

    /// <summary>
    ///     Gets the year in the name of the Revit version.
    /// </summary>
    public string RevitVersion => Revit.RevitVersion;

    /// <summary>
    ///     Gets the file version of <c>Revit.exe</c>, or <see langword="null" /> if it is unknown.
    /// </summary>
    public string? RevitBuild => Revit.RevitBuild;

    /// <summary>
    ///     Gets the version of RevitLookup in Revit.
    /// </summary>
    public string ProductVersion => Revit.ProductVersion;

    /// <summary>
    ///     Gets the documents, the theme, and the background of the views of Revit.
    /// </summary>
    public SessionState State => _state ?? throw CreateNotConnectedException();

    /// <summary>
    ///     Gets the identifier of the process of the add-in, or <see langword="null" /> if the system doesn't name it.
    /// </summary>
    public int? ProcessId { get; private set; }

    /// <summary>
    ///     Gets the requests for a window in the order of the commands in Revit.
    /// </summary>
    public ChannelReader<WindowRequest> WindowRequests => _windowRequests.Reader;

    private InitializeResult Revit => _revit ?? throw CreateNotConnectedException();

    /// <summary>
    ///     Determines whether Revit supports a function.
    /// </summary>
    /// <param name="capability">The function.</param>
    /// <returns><see langword="true" /> if Revit supports the function; otherwise, <see langword="false" />.</returns>
    public bool HasCapability(RevitCapability capability)
    {
        return Revit.Capabilities.Contains(capability);
    }

    /// <summary>
    ///     Determines whether a document closed.
    /// </summary>
    /// <param name="documentId">The identifier of the document.</param>
    /// <returns><see langword="true" /> if a previous state contains the document and the current one doesn't; otherwise, <see langword="false" />.</returns>
    /// <remarks>A document that no state contained, for example an edited family, isn't closed.</remarks>
    public bool IsClosed(string documentId)
    {
        return _knownDocumentIds.Contains(documentId) && State.Documents.All(document => document.Id != documentId);
    }

    /// <summary>
    ///     Returns the identifiers of the objects that are selected in a document.
    /// </summary>
    /// <param name="documentId">The identifier of the document.</param>
    /// <returns>The identifiers of the last selection. The list is empty until the first change of the selection.</returns>
    public IReadOnlyList<string> GetSelection(string documentId)
    {
        return _selections.GetValueOrDefault(documentId, []);
    }

    /// <summary>
    ///     Sets the result of the handshake.
    /// </summary>
    /// <param name="revit">The version, the capabilities, and the first state of Revit.</param>
    /// <param name="processId">The identifier of the process of the add-in, or <see langword="null" />.</param>
    public void Initialize(InitializeResult revit, int? processId)
    {
        _revit = revit;
        ProcessId = processId;

        // An event that arrived before the response is newer
        _state ??= new SessionState
        {
            Documents = revit.Documents,
            Theme = revit.Theme,
            BackgroundColor = revit.BackgroundColor
        };

        AddDocuments(revit.Documents);
    }

    /// <summary>
    ///     Replaces the state of Revit.
    /// </summary>
    /// <param name="state">The new state.</param>
    public void Update(SessionState state)
    {
        _state = state;
        AddDocuments(state.Documents);

        foreach (var documentId in _selections.Keys.Where(IsClosed))
        {
            _selections.TryRemove(documentId, out _);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Replaces the selection in a document.
    /// </summary>
    /// <param name="selection">The new selection.</param>
    public void Update(SelectionState selection)
    {
        _selections[selection.DocumentId] = selection.ObjectIds;
        SelectionChanged?.Invoke(this, selection.DocumentId);
    }

    /// <summary>
    ///     Reports a change of a document.
    /// </summary>
    public void ReportModelChange()
    {
        ModelChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Reports a change of the units of a document.
    /// </summary>
    public void ReportUnitsChange()
    {
        UnitsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Adds a request for a window.
    /// </summary>
    /// <param name="request">The request.</param>
    public void RequestWindow(WindowRequest request)
    {
        _windowRequests.Writer.TryWrite(request);
    }

    private void AddDocuments(IReadOnlyList<OpenDocument> documents)
    {
        ImmutableInterlocked.Update(ref _knownDocumentIds, static (documentIds, addedDocuments) => documentIds.Union(addedDocuments.Select(static document => document.Id)), documents);
    }

    private static InvalidOperationException CreateNotConnectedException()
    {
        return new InvalidOperationException("The session has no Revit before the handshake.");
    }
}
