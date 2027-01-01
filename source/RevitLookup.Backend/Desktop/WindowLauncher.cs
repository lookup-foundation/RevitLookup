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

using Microsoft.Extensions.Logging;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Sessions;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Desktop;

/// <summary>
///     Starts the window process and opens the window with the objects of the commands on the ribbon.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="process">The window process.</param>
/// <param name="documents">The documents with the active one.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="elements">The elements with the active view.</param>
/// <param name="selection">The selection in the window of Revit.</param>
/// <param name="picker">The picks in the active view.</param>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>
///     <para>Only the Revit thread calls a method that doesn't state another thread in its remarks. The task of a method runs on the thread pool and completes after the request to the window.</para>
///     <para>Each request contains the document that is active during the call of the method.</para>
///     <para>If an object is deleted before the window process is ready, the window opens with its last content.</para>
/// </remarks>
internal sealed partial class WindowLauncher<TDocument>(IWindowProcess process, IRevitDocuments<TDocument> documents, ObjectPaths<TDocument> paths, IRevitElements<TDocument> elements, IRevitSelection<TDocument> selection, ObjectPicker<TDocument> picker, ILogger<WindowLauncher<TDocument>> logger) where TDocument : class
{
    private volatile WindowSession<TDocument>? _session;

    /// <summary>
    ///     Connects the commands to a window process.
    /// </summary>
    /// <param name="session">The session of the connection, which receives the next requests.</param>
    /// <remarks>Any thread can call the method.</remarks>
    public void Connect(WindowSession<TDocument> session)
    {
        _session = session;
    }

    /// <summary>
    ///     Opens the window with its last content.
    /// </summary>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenAsync()
    {
        return OpenAsync(sources: null);
    }

    /// <summary>
    ///     Opens the selected objects, or the active view if the selection is empty.
    /// </summary>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenSelectionAsync()
    {
        if (documents.ActiveDocument is not { } document || selection.GetSelection(document) is not { } selectedReferences)
        {
            return OpenAsync();
        }

        var activeView = FindActiveView();

        return OpenFoundAsync(batch => FindObjects(selectedReferences, activeView, batch));
    }

    /// <summary>
    ///     Opens the active view.
    /// </summary>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenActiveViewAsync()
    {
        return OpenAsync(FindActiveView() is { } activeView ? [activeView] : null);
    }

    /// <summary>
    ///     Opens the active document.
    /// </summary>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenDocumentAsync()
    {
        return OpenAsync(documents.ActiveDocument is { } document ? [CreateSource(document, document)] : null);
    }

    /// <summary>
    ///     Waits until the person picks an object in the active view and opens it.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>A task that represents the asynchronous open operation, which completes without the window if the person cancels the pick.</returns>
    public Task PickAsync(PickKind kind)
    {
        var documentId = FindActiveDocumentId();

        return Task.Run(async () =>
        {
            try
            {
                if (await picker.PickAsync(kind, CancellationToken.None).ConfigureAwait(false) is { } picked)
                {
                    await RequestWindowAsync(documentId, _ => [picked]).ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                LogPickFailed(exception, kind);
            }
        });
    }

    /// <summary>
    ///     Opens objects.
    /// </summary>
    /// <param name="sources">The objects, or <see langword="null" /> for the last content of the window. The Revit thread enumerates them in the steps of the request.</param>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenAsync(IEnumerable<InspectedSource<TDocument>>? sources)
    {
        return OpenFoundAsync(sources is null ? null : _ => sources);
    }

    private Task OpenFoundAsync(Func<ObjectBatch<TDocument>, IEnumerable<InspectedSource<TDocument>>>? findSources)
    {
        var documentId = FindActiveDocumentId();

        return Task.Run(() => RequestWindowAsync(documentId, findSources));
    }

    private async Task RequestWindowAsync(string? documentId, Func<ObjectBatch<TDocument>, IEnumerable<InspectedSource<TDocument>>>? findSources)
    {
        try
        {
            if (await process.StartAsync(CancellationToken.None).ConfigureAwait(false) && _session is { } session)
            {
                var objectIds = findSources is null ? [] : await OpenObjectsAsync(session, findSources).ConfigureAwait(false);

                process.AllowForeground();
                session.RequestWindow(documentId, objectIds);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
        {
        }
        catch (Exception exception)
        {
            LogRequestFailed(exception);
        }
    }

    private async Task<IReadOnlyList<string>> OpenObjectsAsync(WindowSession<TDocument> session, Func<ObjectBatch<TDocument>, IEnumerable<InspectedSource<TDocument>>> findSources)
    {
        try
        {
            return await session.OpenAsync(findSources, CancellationToken.None).ConfigureAwait(false);
        }
        catch (ContractException exception)
        {
            LogObjectsMissing(exception);

            return [];
        }
    }

    private IEnumerable<InspectedSource<TDocument>> FindObjects(SelectedReferences<TDocument> selectedReferences, InspectedSource<TDocument>? activeView, ObjectBatch<TDocument> batch)
    {
        batch.Use(selectedReferences.Document);

        var isEmpty = true;

        foreach (var reference in selectedReferences.References)
        {
            if (selection.FindObject(selectedReferences.Document, reference) is { } source)
            {
                isEmpty = false;

                yield return source;
            }
        }

        if (isEmpty && activeView is not null)
        {
            yield return activeView;
        }
    }

    private string? FindActiveDocumentId()
    {
        return documents.ActiveDocument is { } document ? documents.GetDocumentId(document) : null;
    }

    private InspectedSource<TDocument>? FindActiveView()
    {
        return documents.ActiveDocument is { } document && elements.GetActiveView(document) is { } activeView ? CreateSource(activeView, document) : null;
    }

    private InspectedSource<TDocument> CreateSource(object value, TDocument document)
    {
        return new InspectedSource<TDocument>(value, document, paths.GetStart(value)!);
    }

    [LoggerMessage(LogLevel.Error, "Pick of the kind {Kind} failed; the window does not receive an object")]
    private partial void LogPickFailed(Exception exception, PickKind kind);

    [LoggerMessage(LogLevel.Error, "Request for the window failed; the window does not receive the objects of the command")]
    private partial void LogRequestFailed(Exception exception);

    [LoggerMessage(LogLevel.Warning, "Objects of the command could not be opened; the window shows its last content")]
    private partial void LogObjectsMissing(Exception exception);
}
