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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Backend.Sessions;

/// <summary>
///     Represents the session of one connection to the window process.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="session">The state of this Revit.</param>
/// <param name="objects">The open objects of the connection.</param>
internal sealed class WindowSession<TDocument>(ISession session, OpenObjects<TDocument> objects) : ISession where TDocument : class
{
    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged
    {
        add => session.StateChanged += value;
        remove => session.StateChanged -= value;
    }

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged
    {
        add => session.UnitsChanged += value;
        remove => session.UnitsChanged -= value;
    }

    /// <inheritdoc />
    /// <remarks>The identifiers in the request belong to the objects of this connection.</remarks>
    public event EventHandler<WindowRequest>? WindowRequested;

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        return session.InitializeAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return session.GetConfigurationAsync(cancellationToken);
    }

    /// <summary>
    ///     Opens objects for the window.
    /// </summary>
    /// <param name="findSources">The function that finds the objects. The Revit thread enumerates them in the steps of the request.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous open operation.
    ///     The task result contains the identifiers of the objects.
    /// </returns>
    /// <exception cref="Contracts.Errors.ContractException">The document of an object is closed, Revit deleted an object, or Revit didn't start the request within its time limit.</exception>
    public Task<IReadOnlyList<string>> OpenAsync(Func<ObjectBatch<TDocument>, IEnumerable<InspectedSource<TDocument>>> findSources, CancellationToken cancellationToken)
    {
        return objects.RunFirstAsync(batch => Open(findSources.Invoke(batch), batch), cancellationToken);
    }

    /// <summary>
    ///     Requests the window of a document with open objects.
    /// </summary>
    /// <param name="documentId">The identifier of the active document, or <see langword="null" /> if no document is active.</param>
    /// <param name="objectIds">The identifiers of the objects, or an empty list for the last content of the window.</param>
    public void RequestWindow(string? documentId, IReadOnlyList<string> objectIds)
    {
        WindowRequested?.Invoke(this, new WindowRequest { DocumentId = documentId, ObjectIds = objectIds });
    }

    private IEnumerable<IReadOnlyList<string>?> Open(IEnumerable<InspectedSource<TDocument>> sources, ObjectBatch<TDocument> batch)
    {
        var objectIds = new List<string>();

        foreach (var source in sources)
        {
            batch.Use(source);
            objectIds.Add(batch.Add(source));

            yield return null;
        }

        yield return objectIds;
    }
}
