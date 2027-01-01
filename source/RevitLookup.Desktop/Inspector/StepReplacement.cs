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

using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Waits for the first content of the next step while the window shows the previous one.
/// </summary>
/// <param name="details">The details that show the next step together with the list.</param>
/// <param name="timeProvider">The clock of the delay.</param>
/// <param name="show">A function that shows the next step. The argument is <see langword="true" /> if the delay ended before the response of Revit.</param>
internal sealed class StepReplacement(DetailsViewModel details, TimeProvider timeProvider, Action<bool> show)
{
    /// <summary>
    ///     The cancellation of the waiting, or <see langword="null" />.
    /// </summary>
    private CancellationTokenSource? _cancellation;

    /// <summary>
    ///     The time between <see cref="Pause" /> and <see cref="Resume" />, or <see langword="null" />.
    /// </summary>
    private TaskCompletionSource? _pause;

    /// <summary>
    ///     The search of the tree for the rows of the open objects, or <see langword="null" />.
    /// </summary>
    private TaskCompletionSource? _rowSearch;

    /// <summary>
    ///     The start of the waiting, or <see langword="null" />.
    /// </summary>
    private ReplacementStart? _start;

    /// <summary>
    ///     Gets a value indicating whether a call of <see cref="Resume" /> must follow the last call of <see cref="Pause" />.
    /// </summary>
    public bool IsPaused => _pause is not null;

    /// <summary>
    ///     Gets or sets a value indicating whether the tree requests the rows of the open objects.
    /// </summary>
    /// <remarks>The next step waits for the end of these requests.</remarks>
    public bool IsFindingRows
    {
        get => _rowSearch is not null;
        set
        {
            if (value)
            {
                _rowSearch ??= new TaskCompletionSource();
                return;
            }

            var rowSearch = _rowSearch;
            _rowSearch = null;
            rowSearch?.SetResult();
        }
    }

    /// <summary>
    ///     Starts the waiting.
    /// </summary>
    /// <param name="previousStep">The visible step.</param>
    /// <param name="nextStep">The step that replaces it.</param>
    /// <param name="visibleRowCount">The number of the rows that fit into the list.</param>
    /// <param name="shouldWaitForResume"><see langword="true" /> to show the next step after <see cref="Resume" />; <see langword="false" /> to ignore the pause.</param>
    /// <param name="start">The result of <see cref="Cancel" /> to continue the canceled waiting with another step, or <see langword="null" /> for a new one.</param>
    /// <remarks>
    ///     The waiting ends at most <see cref="ContentDelays.Replacement" /> after its start.
    ///     The next step receives the search text that a person changes during the waiting.
    /// </remarks>
    public void Start(InspectorStep previousStep, InspectorStep nextStep, int visibleRowCount, bool shouldWaitForResume, ReplacementStart? start)
    {
        _ = WaitAsync(previousStep, nextStep, visibleRowCount, shouldWaitForResume ? _pause?.Task ?? Task.CompletedTask : Task.CompletedTask, start ?? new ReplacementStart(timeProvider.GetTimestamp(), previousStep.SearchText));
    }

    /// <summary>
    ///     Cancels the waiting. The next step doesn't appear.
    /// </summary>
    /// <returns>The start of the canceled waiting, or <see langword="null" /> if no step replaced another one.</returns>
    public ReplacementStart? Cancel()
    {
        var cancellation = _cancellation;
        var start = _start;
        _cancellation = null;
        _start = null;
        cancellation?.Cancel();

        return start;
    }

    /// <summary>
    ///     Retains the previous step until <see cref="Resume" />, but at most until the end of the delay.
    /// </summary>
    public void Pause()
    {
        _pause ??= new TaskCompletionSource();
    }

    /// <summary>
    ///     Continues the waiting after <see cref="Pause" />.
    /// </summary>
    public void Resume()
    {
        var pause = _pause;
        _pause = null;
        pause?.SetResult();
    }

    private async Task WaitAsync(InspectorStep previousStep, InspectorStep nextStep, int visibleRowCount, Task pause, ReplacementStart start)
    {
        using var replacement = new CancellationTokenSource();
        var remainingDelay = ContentDelays.Replacement - timeProvider.GetElapsedTime(start.Timestamp);
        using var delay = new CancellationTokenSource(remainingDelay > TimeSpan.Zero ? remainingDelay : TimeSpan.Zero, timeProvider);
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(replacement.Token, delay.Token);
        _cancellation = replacement;
        _start = start;

        try
        {
            await nextStep.PrepareAsync(visibleRowCount, waiting.Token);
            await Task.WhenAll(details.PrepareAsync(nextStep, replacement.Token), PrepareHiddenRowsAsync(waiting.Token)).WaitAsync(waiting.Token);
        }
        catch (OperationCanceledException) when (waiting.IsCancellationRequested)
        {
        }

        if (_cancellation != replacement)
        {
            return;
        }

        _cancellation = null;
        _start = null;

        if (previousStep.SearchText != start.SearchText)
        {
            nextStep.SearchText = previousStep.SearchText;
        }

        show.Invoke(delay.IsCancellationRequested);

        async Task PrepareHiddenRowsAsync(CancellationToken cancellationToken)
        {
            await pause.WaitAsync(cancellationToken);

            while (_rowSearch is { } rowSearch)
            {
                await rowSearch.Task.WaitAsync(cancellationToken);
            }

            await nextStep.PrepareHiddenRowsAsync(cancellationToken);
        }
    }

    /// <summary>
    ///     Represents the moment when a person opened another path and the search text at this moment.
    /// </summary>
    /// <param name="Timestamp">The time by the clock.</param>
    /// <param name="SearchText">The search text of the previous step.</param>
    public readonly record struct ReplacementStart(long Timestamp, string SearchText);
}
