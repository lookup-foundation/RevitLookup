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

namespace RevitLookup.Backend.Tests.Sessions;

/// <summary>
///     Represents the session of a Revit without documents.
/// </summary>
internal sealed class FakeSession : ISession
{
    /// <inheritdoc />
    public event EventHandler<SessionState>? StateChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public event EventHandler<OpenDocument>? UnitsChanged;

    /// <inheritdoc />
    public event EventHandler<WindowRequest>? WindowRequested
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    ///     Reports a change of the units.
    /// </summary>
    /// <param name="document">The document that has the units.</param>
    public void ChangeUnits(OpenDocument document)
    {
        UnitsChanged?.Invoke(this, document);
    }
}
