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

namespace RevitLookup.Desktop.Objects.Copying;

/// <summary>
///     Represents the copying of one half of a section, which a person can cancel.
/// </summary>
/// <remarks>The user interface thread calls the methods.</remarks>
internal sealed class CopyOperation
{
    private CancellationTokenSource? _cancellation;

    /// <summary>
    ///     Creates a text in place of the previous one.
    /// </summary>
    /// <param name="create">The function that creates the text.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the text, or <see langword="null" /> if a person canceled the operation or started another one.
    /// </returns>
    public async Task<string?> RunAsync(Func<CancellationToken, Task<string>> create)
    {
        TryCancel();
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        try
        {
            var text = await create(cancellation.Token);

            return cancellation.IsCancellationRequested ? null : text;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            _cancellation = _cancellation == cancellation ? null : _cancellation;
        }
    }

    /// <summary>
    ///     Attempts to cancel the operation.
    /// </summary>
    /// <returns><see langword="true" /> if an operation was active; otherwise, <see langword="false" />.</returns>
    public bool TryCancel()
    {
        if (_cancellation is null)
        {
            return false;
        }

        _cancellation.Cancel();
        _cancellation = null;

        return true;
    }
}
