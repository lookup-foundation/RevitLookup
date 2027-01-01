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

using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Testing.Sessions;

/// <summary>
///     Represents a session of an emulated Revit with a version that no other test uses.
/// </summary>
/// <param name="session">The session of the emulated Revit.</param>
/// <param name="revitVersion">The version, which is a part of the name of the pipe.</param>
internal sealed class TestSession(ISession session, string revitVersion) : ISession
{
    private int _initializationCount;

    /// <summary>
    ///     Gets the number of the completed initializations.
    /// </summary>
    public int InitializationCount => Volatile.Read(ref _initializationCount);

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
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add => session.WindowRequested += value;
        remove => session.WindowRequested -= value;
    }

    /// <inheritdoc />
    public async Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        var result = await session.InitializeAsync(request, cancellationToken) with { RevitVersion = revitVersion };
        Interlocked.Increment(ref _initializationCount);

        return result;
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return session.GetConfigurationAsync(cancellationToken);
    }
}
