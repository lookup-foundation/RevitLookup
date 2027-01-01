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

using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Determines the moments in which the tree reads the changes of the model.
/// </summary>
/// <param name="timeProvider">The clock of the updates.</param>
/// <param name="update">The function that reads the current state of the model.</param>
/// <remarks>
///     The first change starts an update at once. The changes during this update start the next one after <see cref="InspectorViewModel.ReplacementDelay" />.
///     The user interface thread calls the methods.
/// </remarks>
internal sealed class TreeRefreshSchedule(TimeProvider timeProvider, Func<Task> update) : IDisposable
{
    private readonly RequestCancellation _cancellation = new();
    private bool _isActive;
    private bool _isOutdated;

    /// <summary>
    ///     Starts an update after a change of the model.
    /// </summary>
    public void Report()
    {
        _isOutdated = true;

        if (!_isActive)
        {
            _ = UpdateAsync();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _cancellation.Dispose();
    }

    private async Task UpdateAsync()
    {
        _isActive = true;

        try
        {
            while (_isOutdated)
            {
                _isOutdated = false;
                await update.Invoke();
                await Task.Delay(InspectorViewModel.ReplacementDelay, timeProvider, _cancellation.Token);
            }
        }
        catch (OperationCanceledException) when (_cancellation.Token.IsCancellationRequested)
        {
        }
        finally
        {
            _isActive = false;
        }
    }
}
