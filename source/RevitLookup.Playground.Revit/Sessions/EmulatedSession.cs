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

using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Sessions;

/// <summary>
///     Represents the versions, the capabilities, and the state of the emulated Revit.
/// </summary>
internal sealed class EmulatedSession : ISession
{
    private readonly string _productVersion;
    private readonly RevitQueue _queue;
    private readonly EmulatedRevit _revit;

    private volatile SessionState _state;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedSession" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the state.</param>
    /// <param name="queue">The queue that recognizes an active script.</param>
    /// <param name="productVersion">The version of the installed RevitLookup.</param>
    public EmulatedSession(EmulatedRevit revit, RevitQueue queue, string productVersion)
    {
        _productVersion = productVersion;
        _revit = revit;
        _queue = queue;
        _state = revit.Run(ReadState);

        revit.StateChanged += (_, _) =>
        {
            _state = ReadState();
            RaiseStateChanged();
        };

        queue.WaitReasonChanged += (_, _) => RaiseStateChanged();
        revit.UnitsChanged += (_, document) => UnitsChanged?.Invoke(this, CreateDocument(document));
    }

    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged;

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged;

    /// <inheritdoc />
    /// <remarks>Only <see cref="WindowSession{TDocument}" /> raises the event.</remarks>
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add { }
        remove { }
    }

    /// <summary>
    ///     Gets or initializes a value indicating whether the initialization raises <see cref="StateChanged" /> for a wait that started before the connection.
    /// </summary>
    /// <remarks>The registration for the command line initializes its session after each <see cref="StateChanged" />.</remarks>
    public bool ShouldReportWait { get; init; }

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        var state = GetCurrentState();

        // The result doesn't contain the reason of a waiting that started before the connection
        if (ShouldReportWait && state.WaitReason is not null)
        {
            StateChanged?.Invoke(this, state);
        }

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

    /// <summary>
    ///     Selects the capabilities of a version.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The capabilities.</returns>
    public static IReadOnlyList<RevitCapability> GetCapabilities(int revitVersion)
    {
        var capabilities = new List<RevitCapability> { RevitCapability.UserInterface };

        if (revitVersion >= 2023)
        {
            capabilities.Add(RevitCapability.GeometrySelection);
        }

        if (revitVersion >= 2024)
        {
            capabilities.Add(RevitCapability.Theme);
        }

        if (revitVersion >= 2025)
        {
            capabilities.Add(RevitCapability.Scripts);
        }

        return capabilities;
    }

    private OpenDocument CreateDocument(SampleDocument document)
    {
        return new OpenDocument { Id = document.Id, Name = document.Name, IsActive = document == _revit.Session.ActiveDocument };
    }

    private void RaiseStateChanged()
    {
        StateChanged?.Invoke(this, GetCurrentState());
    }

    /// <summary>
    ///     Adds the active script to the last state.
    /// </summary>
    /// <remarks>Any thread can call the method, because it doesn't read the document that a script uses.</remarks>
    private SessionState GetCurrentState()
    {
        return _queue.WaitReason is WaitReason.ScriptActive ? _state with { WaitReason = WaitReason.ScriptActive } : _state;
    }

    private SessionState ReadState()
    {
        return new SessionState
        {
            Documents = [.._revit.Session.Documents.Select(CreateDocument)],
            WaitReason = _revit.WaitReason,
            Theme = GetCapabilities(_revit.Session.RevitVersion).Contains(RevitCapability.Theme) ? _revit.Theme : null,
            BackgroundColor = _revit.Session.BackgroundColor
        };
    }
}
