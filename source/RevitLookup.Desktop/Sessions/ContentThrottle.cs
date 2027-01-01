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

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Determines the moments in which the window replaces a content while Revit reads the next one.
/// </summary>
/// <param name="timeProvider">The clock of the delays.</param>
/// <param name="update">The function that shows the content that Revit has returned.</param>
/// <remarks>
///     The complete content replaces the previous one at once.
///     The incomplete content appears after <see cref="InspectorViewModel.ReplacementDelay" />, and the same time passes between its updates.
/// </remarks>
internal sealed class ContentThrottle(TimeProvider timeProvider, Action update)
{
    private bool _isReplacing;
    private long? _startTimestamp;
    private CancellationTokenSource? _waiting;

    /// <summary>
    ///     Starts the replacement of the visible content.
    /// </summary>
    /// <remarks>If a replacement is active, its delay continues.</remarks>
    public void Start()
    {
        if (!_isReplacing)
        {
            Restart();
            _isReplacing = true;
            _ = UpdateAfterDelayAsync();
        }
    }

    /// <summary>
    ///     Starts the time until the next update after another part of the window showed the content.
    /// </summary>
    public void Restart()
    {
        Stop();
        _startTimestamp = timeProvider.GetTimestamp();
    }

    /// <summary>
    ///     Shows the content after a response, or at the end of the active delay.
    /// </summary>
    /// <param name="isComplete"><see langword="true" /> if the content has no unread part; otherwise, <see langword="false" />.</param>
    public void Report(bool isComplete)
    {
        if (isComplete && _isReplacing)
        {
            Update();
        }
        else if (_waiting is null)
        {
            _ = UpdateAfterDelayAsync();
        }
    }

    /// <summary>
    ///     Shows the content at once.
    /// </summary>
    public void Update()
    {
        Restart();
        update();
    }

    /// <summary>
    ///     Ends the time until the next update, because the last one had nothing to show.
    /// </summary>
    public void SkipInterval()
    {
        _startTimestamp = null;
    }

    /// <summary>
    ///     Cancels the next update.
    /// </summary>
    public void Stop()
    {
        var waiting = _waiting;
        _waiting = null;
        _isReplacing = false;
        waiting?.Cancel();
    }

    private async Task UpdateAfterDelayAsync()
    {
        var delay = _startTimestamp is { } startTimestamp ? InspectorViewModel.ReplacementDelay - timeProvider.GetElapsedTime(startTimestamp) : TimeSpan.Zero;
        if (delay > TimeSpan.Zero)
        {
            using var waiting = new CancellationTokenSource();
            _waiting = waiting;

            try
            {
                await Task.Delay(delay, timeProvider, waiting.Token);
            }
            catch (OperationCanceledException) when (waiting.IsCancellationRequested)
            {
                return;
            }

            _waiting = null;
        }

        Update();
    }
}
