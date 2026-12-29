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

using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.UI;
using RevitLookup.Backend.Events;
using RevitLookup.Sessions;

namespace RevitLookup.Events;

/// <summary>
///     Represents the applications and the open documents of this Revit, which raise its events.
/// </summary>
internal sealed class RevitEventSenders : IRevitEventSenders, IDisposable
{
    private readonly RevitSession _session;

    private object[]? _applications;
    private bool _isDisposed;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitEventSenders" /> class.
    /// </summary>
    /// <param name="application">The application that opens the documents.</param>
    /// <param name="session">The session with the open documents.</param>
    /// <remarks>The session receives the events of the application first, because the add-in creates it before the senders.</remarks>
    public RevitEventSenders(ControlledApplication application, RevitSession session)
    {
        _session = session;

        application.DocumentCreated += (_, _) => RaiseChanged();
        application.DocumentOpened += (_, _) => RaiseChanged();
        session.DocumentClosed += (_, _) => RaiseChanged();
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<RevitEvent> Events { get; } = [..RevitEvent.GetEvents(typeof(UIApplication)), ..RevitEvent.GetEvents(typeof(Autodesk.Revit.ApplicationServices.Application)), ..RevitEvent.GetEvents(typeof(Document))];

    /// <inheritdoc />
    public IReadOnlyList<object> Current
    {
        get
        {
            if (_isDisposed)
            {
                return [];
            }

            _applications ??= [RevitContext.UiApplication, RevitContext.Application];

            return [.._applications, .._session.GetOpenDocuments()];
        }
    }

    /// <inheritdoc />
    /// <remarks>Each client removes its handlers during the call. Only the Revit thread calls the method.</remarks>
    public void Dispose()
    {
        _isDisposed = true;
        RaiseChanged();
    }

    private void RaiseChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
