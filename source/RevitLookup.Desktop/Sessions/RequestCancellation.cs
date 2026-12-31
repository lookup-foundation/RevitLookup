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

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Represents the cancellation of requests that replace each other.
/// </summary>
/// <remarks>The user interface thread calls the methods.</remarks>
internal sealed class RequestCancellation : IDisposable
{
    private CancellationTokenSource? _source;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RequestCancellation" /> class.
    /// </summary>
    public RequestCancellation()
    {
        Restart();
    }

    /// <summary>
    ///     Gets the token of the next requests.
    /// </summary>
    /// <remarks>After the disposal, the token is canceled.</remarks>
    public CancellationToken Token { get; private set; }

    /// <summary>
    ///     Cancels the active requests and creates a token for the next ones.
    /// </summary>
    public void Restart()
    {
        Dispose();
        _source = new CancellationTokenSource();
        Token = _source.Token;
    }

    /// <inheritdoc />
    /// <remarks>The method cancels the active requests.</remarks>
    public void Dispose()
    {
        _source?.Cancel();
        _source?.Dispose();
        _source = null;
    }
}
