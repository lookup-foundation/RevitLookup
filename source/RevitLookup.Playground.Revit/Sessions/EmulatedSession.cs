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
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Sessions;

/// <summary>
///     Represents the versions, the capabilities, and the state of the emulated Revit.
/// </summary>
internal sealed class EmulatedSession : ISession
{
    private readonly OpenObjects _objects;
    private readonly string _productVersion;
    private readonly EmulatedRevit _revit;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedSession" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the state.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="productVersion">The version of the installed RevitLookup.</param>
    public EmulatedSession(EmulatedRevit revit, OpenObjects objects, string productVersion)
    {
        _productVersion = productVersion;
        _revit = revit;
        _objects = objects;

        revit.StateChanged += (_, _) => StateChanged?.Invoke(this, CreateState());
        revit.UnitsChanged += (_, document) => UnitsChanged?.Invoke(this, CreateDocument(document));
    }

    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged;

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged;

    /// <inheritdoc />
    public event EventHandler<WindowRequest>? WindowRequested;

    /// <inheritdoc />
    /// <remarks>The identifiers and the subscriptions of the previous connection aren't valid after the call.</remarks>
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        _objects.Clear();

        var state = _revit.Run(CreateState);

        // The result doesn't contain the reason of a waiting that started before the connection
        if (state.WaitReason is not null)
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
            Theme = state.Theme
        });
    }

    /// <summary>
    ///     Requests the window as a command on the ribbon does.
    /// </summary>
    /// <param name="items">The objects that the window opens.</param>
    public void RequestWindow(IEnumerable<SampleObject> items)
    {
        var objectIds = _revit.Run(() => items.Select(item => _objects.Open(item).Id).ToArray());
        WindowRequested?.Invoke(this, new WindowRequest { ObjectIds = objectIds });
    }

    /// <summary>
    ///     Requests the window for an object that a person picked.
    /// </summary>
    /// <param name="pickedObject">The open object.</param>
    public void RequestWindow(OpenObject pickedObject)
    {
        WindowRequested?.Invoke(this, new WindowRequest { ObjectIds = [pickedObject.Id] });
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

    private static OpenDocument CreateDocument(SampleDocument document)
    {
        return new OpenDocument { Id = document.Id, Name = document.Name };
    }

    private SessionState CreateState()
    {
        return new SessionState
        {
            Documents = [.._revit.Session.Documents.Select(CreateDocument)],
            WaitReason = _revit.WaitReason,
            Theme = GetCapabilities(_revit.Session.RevitVersion).Contains(RevitCapability.Theme) ? _revit.Theme : null
        };
    }
}
