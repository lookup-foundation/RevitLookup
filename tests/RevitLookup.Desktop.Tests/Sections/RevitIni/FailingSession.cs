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

namespace RevitLookup.Desktop.Tests.Sections.RevitIni;

/// <summary>
///     Represents the session of an add-in that can't find the files with the settings until <see cref="IsFailing" /> changes.
/// </summary>
/// <param name="session">The session of the emulated add-in.</param>
internal sealed class FailingSession(ISession session) : ISession
{
    /// <summary>
    ///     The message of each failed request.
    /// </summary>
    public const string Message = "The add-in could not read the data";

    /// <summary>
    ///     Gets or sets a value indicating whether each request for the files fails.
    /// </summary>
    public bool IsFailing { get; set; } = true;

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
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        return session.InitializeAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return IsFailing ? Task.FromException<RevitConfiguration>(new InvalidOperationException(Message)) : session.GetConfigurationAsync(cancellationToken);
    }
}
