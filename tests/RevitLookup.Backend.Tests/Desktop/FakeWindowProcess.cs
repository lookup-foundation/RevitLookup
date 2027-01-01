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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Desktop;

/// <summary>
///     Represents a window process that shows the values of the requested objects.
/// </summary>
/// <param name="scopeFactory">The factory of the connections.</param>
internal sealed class FakeWindowProcess(IServiceScopeFactory scopeFactory) : IWindowProcess, IDisposable
{
    private IServiceScope? _connection;
    private bool _isForegroundAllowed;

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
        if (_connection is not null)
        {
            return Task.FromResult(true);
        }

        StartCount++;

        if (IsFailing)
        {
            return Task.FromResult(false);
        }

        _connection = scopeFactory.CreateScope();
        var objects = _connection.ServiceProvider.GetRequiredService<OpenObjects<SampleDocument>>();
        var session = _connection.ServiceProvider.GetRequiredService<WindowSession<SampleDocument>>();
        session.WindowRequested += (_, request) =>
        {
            Requests.Add((request.DocumentId, [..request.ObjectIds.Select(objectId => objects.Registry.Resolve(objectId).Value)], _isForegroundAllowed));
            _isForegroundAllowed = false;
        };

        _connection.ServiceProvider.GetRequiredService<WindowLauncher<SampleDocument>>().Connect(session);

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
        _connection?.Dispose();
        _connection = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Crash();
    }
}
