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

using Avalonia.Headless;
using Avalonia.Threading;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Testing.Requests;

namespace RevitLookup.Desktop.Testing.Headless;

/// <summary>
///     Records the different contents of a window while the clock of the test advances.
/// </summary>
/// <typeparam name="TContent">The type of the content, whose values determine the equality.</typeparam>
/// <param name="timeProvider">The clock of the window and the emulated Revit.</param>
/// <param name="read">The function that reads the visible content.</param>
/// <remarks>
///     The first frames have a distance of one millisecond, which shows the fast responses of Revit.
///     The next ones have a distance of 10 milliseconds, which is shorter than a frame of a display with 60 Hz.
/// </remarks>
internal sealed class FrameRecorder<TContent>(FakeTimeProvider timeProvider, Func<TContent> read) where TContent : notnull
{
    private static readonly TimeSpan FastResponseDuration = TimeSpan.FromMilliseconds(100);

    private readonly List<Frame> _frames = [];

    /// <summary>
    ///     Gets the first frame of each content, starting with the content before the recording.
    /// </summary>
    public IReadOnlyList<Frame> Frames => _frames;

    /// <summary>
    ///     Records the frames after an action.
    /// </summary>
    /// <param name="duration">The time of the recording.</param>
    /// <param name="act">The action.</param>
    public void Record(TimeSpan duration, Action act)
    {
        var startTimestamp = timeProvider.GetTimestamp();
        _frames.Add(new Frame(TimeSpan.Zero, read()));
        act();

        while (timeProvider.GetElapsedTime(startTimestamp) is var time && time <= duration)
        {
            Receive();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Receive();

            if (read() is var content && !content.Equals(_frames[^1].Content))
            {
                _frames.Add(new Frame(time, content));
            }

            timeProvider.Advance(TimeSpan.FromMilliseconds(time < FastResponseDuration ? 1 : 10));
        }
    }

    private static void Receive()
    {
        Dispatcher.UIThread.RunJobs();
        DirectRequests.Current?.Receive();
    }

    /// <summary>
    ///     Represents the first frame of a content.
    /// </summary>
    /// <param name="Time">The time after the start of the recording.</param>
    /// <param name="Content">The content.</param>
    public sealed record Frame(TimeSpan Time, TContent Content);
}
