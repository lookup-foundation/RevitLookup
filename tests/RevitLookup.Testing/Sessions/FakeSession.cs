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
///     Represents the session of an add-in in Revit with one open document.
/// </summary>
internal sealed class FakeSession : ISession
{
    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged;

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged;

    /// <inheritdoc />
    public event EventHandler<WindowRequest>? WindowRequested;

    /// <summary>
    ///     Gets the exception that the handshake throws.
    /// </summary>
    public Exception? Failure { get; init; }

    /// <summary>
    ///     Gets the year in the name of the Revit version.
    /// </summary>
    public string RevitVersion { get; init; } = "2027";

    /// <summary>
    ///     Gets the paths of the files with the settings.
    /// </summary>
    public RevitConfiguration Configuration { get; init; } = new() { Path = "Revit.ini", DefaultPath = "UserDataCache/Revit.ini", JournalPath = "Journals/journal.0042.txt" };

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        return Task.FromResult(new InitializeResult
        {
            ProtocolVersion = ProtocolVersion.Current,
            ProductVersion = ProductVersion.Current,
            RevitVersion = RevitVersion,
            Language = "en-US",
            Capabilities = [RevitCapability.UserInterface],
            Documents = [new OpenDocument { Id = "d:1", Name = "Tower.rvt", IsActive = true }],
            BackgroundColor = "#FFFFFF"
        });
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Configuration);
    }

    /// <summary>
    ///     Raises <see cref="StateChanged" />.
    /// </summary>
    public void ChangeState(SessionState state)
    {
        StateChanged?.Invoke(this, state);
    }

    /// <summary>
    ///     Raises <see cref="UnitsChanged" />.
    /// </summary>
    public void ChangeUnits(OpenDocument document)
    {
        UnitsChanged?.Invoke(this, document);
    }

    /// <summary>
    ///     Raises <see cref="WindowRequested" />.
    /// </summary>
    public void RequestWindow(WindowRequest request)
    {
        WindowRequested?.Invoke(this, request);
    }
}
