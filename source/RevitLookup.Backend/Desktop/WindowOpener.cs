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
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Sessions;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Backend.Desktop;

/// <summary>
///     Opens the window at the objects that the commands of the ribbon select.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="process">The window process.</param>
/// <param name="model">The model with the active document.</param>
/// <param name="elements">The elements with the active view.</param>
/// <param name="selection">The selection in the window of Revit.</param>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>
///     <para>Only the Revit thread calls a method that doesn't state another thread in its remarks. The task of a method runs on the thread pool and completes after the request to the window.</para>
///     <para>Each request contains the document that is active during the call of the method.</para>
///     <para>If an object is deleted before the window process is ready, the window opens with its last content.</para>
/// </remarks>
internal sealed partial class WindowOpener<TDocument>(IWindowProcess process, IRevitModel<TDocument> model, IRevitElements<TDocument> elements, IRevitSelection<TDocument> selection, ILogger logger) where TDocument : class
{
    private volatile WindowSession<TDocument>? _session;

    /// <summary>
    ///     Creates the session of a new connection to the window process.
    /// </summary>
    /// <param name="session">The state of this Revit.</param>
    /// <param name="objects">The open objects of the connection.</param>
    /// <returns>The session that receives the next requests.</returns>
    /// <remarks>Any thread can call the method.</remarks>
    public ISession CreateSession(ISession session, OpenObjects<TDocument> objects)
    {
        var windowSession = new WindowSession<TDocument>(session, objects);
        _session = windowSession;

        return windowSession;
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
        return OpenAsync(model.ActiveDocument is { } document && selection.GetSelection(document) is { } selectedReferences ? FindObjects(selectedReferences, FindActiveView()) : null);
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
        return OpenAsync(model.ActiveDocument is { } document ? [CreateSource(document, document)] : null);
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
                if (await selection.PickAsync(kind, CancellationToken.None).ConfigureAwait(false) is { } picked)
                {
                    await RequestWindowAsync(documentId, [picked]).ConfigureAwait(false);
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
        var documentId = FindActiveDocumentId();

        return Task.Run(() => RequestWindowAsync(documentId, sources));
    }

    private async Task RequestWindowAsync(string? documentId, IEnumerable<InspectedSource<TDocument>>? sources)
    {
        try
        {
            if (await process.StartAsync(CancellationToken.None).ConfigureAwait(false) && _session is { } session)
            {
                var objectIds = sources is null ? [] : await OpenObjectsAsync(session, sources).ConfigureAwait(false);

                // The permission ends with the next input of the person, for example when the person releases the key of the shortcut
                process.AllowForeground();
                session.RequestWindow(documentId, objectIds);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
        {
            // Revit or the window process closed during the request
        }
        catch (Exception exception)
        {
            LogRequestFailed(exception);
        }
    }

    private async Task<IReadOnlyList<string>> OpenObjectsAsync(WindowSession<TDocument> session, IEnumerable<InspectedSource<TDocument>> sources)
    {
        try
        {
            return await session.OpenAsync(sources, CancellationToken.None).ConfigureAwait(false);
        }
        catch (ContractException exception)
        {
            LogObjectsMissing(exception);

            return [];
        }
    }

    private IEnumerable<InspectedSource<TDocument>> FindObjects(SelectedReferences<TDocument> selectedReferences, InspectedSource<TDocument>? activeView)
    {
        var isEmpty = true;

        foreach (var reference in selectedReferences.References)
        {
            model.EnsureOpen(selectedReferences.Document);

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
        return model.ActiveDocument is { } document ? model.GetDocumentId(document) : null;
    }

    private InspectedSource<TDocument>? FindActiveView()
    {
        return model.ActiveDocument is { } document && elements.GetActiveView(document) is { } activeView ? CreateSource(activeView, document) : null;
    }

    private InspectedSource<TDocument> CreateSource(object value, TDocument document)
    {
        return new InspectedSource<TDocument>(value, document, model.GetPathStart(value)!);
    }

    [LoggerMessage(LogLevel.Error, "The pick of the kind {Kind} failed")]
    private partial void LogPickFailed(Exception exception, PickKind kind);

    [LoggerMessage(LogLevel.Error, "The request for the window failed")]
    private partial void LogRequestFailed(Exception exception);

    [LoggerMessage(LogLevel.Warning, "Revit didn't open the objects of the command, and the window shows its last content")]
    private partial void LogObjectsMissing(Exception exception);
}
