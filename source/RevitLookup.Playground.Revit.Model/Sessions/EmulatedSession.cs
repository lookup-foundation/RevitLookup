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

using Microsoft.Extensions.Hosting;
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents the versions, the capabilities, the state, and the files with the settings of the emulated Revit.
/// </summary>
internal sealed class EmulatedSession : ISession, IHostedService
{
    private readonly RevitFolders _folders;
    private readonly string _productVersion;
    private readonly EmulatedRevit _revit;
    private readonly RevitState _state;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedSession" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the state.</param>
    /// <param name="queue">The queue that reports the reason for the wait of the requests.</param>
    /// <param name="folders">The folders with the settings.</param>
    /// <param name="productVersion">The version of the installed RevitLookup.</param>
    public EmulatedSession(EmulatedRevit revit, RevitQueue queue, RevitFolders folders, string productVersion)
    {
        _folders = folders;
        _productVersion = productVersion;
        _revit = revit;
        _state = new RevitState(queue, revit.Run(ReadState));
    }

    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged
    {
        add => _state.Changed += value;
        remove => _state.Changed -= value;
    }

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged;

    /// <inheritdoc />
    /// <remarks>Only <see cref="WindowSession{TDocument}" /> raises the event.</remarks>
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _revit.StateChanged += OnRevitStateChanged;
        _revit.UnitsChanged += OnRevitUnitsChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _revit.StateChanged -= OnRevitStateChanged;
        _revit.UnitsChanged -= OnRevitUnitsChanged;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        var state = _state.Current;

        return Task.FromResult(new InitializeResult
        {
            ProtocolVersion = ProtocolVersion.Current,
            ProductVersion = _productVersion,
            RevitVersion = $"{_revit.Session.RevitVersion}",
            RevitBuild = $"{_revit.Session.RevitVersion % 100}.4.0.32",
            Language = "en-US",
            Capabilities = GetCapabilities(_revit.Session.RevitVersion),
            Documents = state.Documents,
            Theme = state.Theme,
            BackgroundColor = state.BackgroundColor
        });
    }

    /// <inheritdoc />
    /// <remarks>The first call creates the files.</remarks>
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(_folders.GetConfiguration());
    }

    /// <summary>
    ///     Selects the capabilities of a version.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The capabilities.</returns>
    public static IReadOnlyList<RevitCapability> GetCapabilities(int revitVersion)
    {
        var capabilities = new List<RevitCapability> { RevitCapability.UserInterface };

        if (revitVersion >= RevitFeatures.ReferenceSelection)
        {
            capabilities.Add(RevitCapability.GeometrySelection);
        }

        if (revitVersion >= RevitFeatures.Theme)
        {
            capabilities.Add(RevitCapability.Theme);
        }

        if (revitVersion >= RevitFeatures.Net8)
        {
            capabilities.Add(RevitCapability.Scripts);
        }

        return capabilities;
    }

    private OpenDocument CreateDocument(SampleDocument document)
    {
        return new OpenDocument { Id = document.Id, Name = document.Name, IsActive = document == _revit.Session.ActiveDocument };
    }

    private void OnRevitStateChanged(object? sender, EventArgs eventArgs)
    {
        var state = ReadState();
        var previousState = _state.Current;

        if (!state.Documents.SequenceEqual(previousState.Documents) || state.Theme != previousState.Theme || state.BackgroundColor != previousState.BackgroundColor)
        {
            _state.Update(state);
        }
    }

    private void OnRevitUnitsChanged(object? sender, SampleDocumentEventArgs eventArgs)
    {
        UnitsChanged?.Invoke(this, CreateDocument(eventArgs.Document));
    }

    private SessionState ReadState()
    {
        return new SessionState
        {
            Documents = [.._revit.Session.Documents.Select(CreateDocument)],
            Theme = GetCapabilities(_revit.Session.RevitVersion).Contains(RevitCapability.Theme) ? _revit.Settings.Theme : null,
            BackgroundColor = _revit.Session.BackgroundColor
        };
    }
}
