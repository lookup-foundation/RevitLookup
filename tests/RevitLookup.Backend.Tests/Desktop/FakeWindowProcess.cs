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

using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Backend.Tests.Desktop;

/// <summary>
///     Represents a window process that shows the values of the requested objects.
/// </summary>
/// <param name="queue">The queue of the Revit thread.</param>
/// <param name="model">The model with the objects.</param>
internal sealed class FakeWindowProcess(RevitQueue queue, FakeRevitModel model) : IWindowProcess, IDisposable
{
    private bool _isForegroundAllowed;
    private OpenObjects<SampleDocument>? _objects;

    /// <summary>
    ///     Gets or initializes the function that creates the session of a connection.
    /// </summary>
    public required Func<ISession, OpenObjects<SampleDocument>, ISession> CreateSession { get; init; }

    /// <summary>
    ///     Gets or sets a value indicating whether the process fails before its connection.
    /// </summary>
    public bool IsFailing { get; set; }

    /// <summary>
    ///     Gets the number of the started processes.
    /// </summary>
    public int StartCount { get; private set; }

    /// <summary>
    ///     Gets the document and the values of each request, with a value indicating whether the window can take the focus.
    /// </summary>
    public List<(string? DocumentId, IReadOnlyList<object> Values, bool IsInFront)> Requests { get; } = [];

    /// <inheritdoc />
    public Task<bool> StartAsync(CancellationToken cancellationToken)
    {
        if (_objects is not null)
        {
            return Task.FromResult(true);
        }

        StartCount++;

        if (IsFailing)
        {
            return Task.FromResult(false);
        }

        var objects = new OpenObjects<SampleDocument>(queue, model);
        CreateSession.Invoke(new FakeSession(), objects).WindowRequested += (_, request) =>
        {
            Requests.Add((request.DocumentId, [..request.ObjectIds.Select(objectId => objects.Registry.Resolve(objectId).Value)], _isForegroundAllowed));
            _isForegroundAllowed = false;
        };
        _objects = objects;

        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public void AllowForeground()
    {
        _isForegroundAllowed = true;
    }

    /// <summary>
    ///     Ends the process with its connection.
    /// </summary>
    public void Crash()
    {
        _objects?.Dispose();
        _objects = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Crash();
    }
}
