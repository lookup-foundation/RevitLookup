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

namespace RevitLookup.Contracts.Background;

/// <summary>
///     Represents the only background process that listens on a pipe.
/// </summary>
/// <remarks>The instance is a named mutex. The operating system releases the mutex when the process ends.</remarks>
public sealed class BackgroundInstance : IDisposable
{
    private readonly Mutex _mutex;

    private BackgroundInstance(Mutex mutex)
    {
        _mutex = mutex;
    }

    /// <summary>
    ///     Determines whether a background process listens on a pipe, starts, or stops.
    /// </summary>
    /// <param name="pipeName">The name of the pipe.</param>
    /// <returns><see langword="true" /> if the mutex of the process exists; otherwise, <see langword="false" />.</returns>
    public static bool Exists(string pipeName)
    {
        try
        {
            var exists = Mutex.TryOpenExisting(CreateMutexName(pipeName), out var mutex);
            mutex?.Dispose();

            return exists;
        }
        catch (UnauthorizedAccessException)
        {
            // An elevated Revit started the process
            return true;
        }
    }

    /// <summary>
    ///     Waits until this process is the only one for a pipe.
    /// </summary>
    /// <param name="pipeName">The name of the pipe.</param>
    /// <param name="timeout">The time to wait for the end of another background process.</param>
    /// <returns>The instance, or <see langword="null" /> if another process still runs after the timeout.</returns>
    /// <remarks>The thread that calls the method owns the instance. The thread must run until the process ends.</remarks>
    public static BackgroundInstance? Acquire(string pipeName, TimeSpan timeout)
    {
        Mutex mutex;

        try
        {
            mutex = new Mutex(initiallyOwned: false, CreateMutexName(pipeName));
        }
        catch (UnauthorizedAccessException)
        {
            // An elevated Revit started the other process
            return null;
        }

        try
        {
            if (mutex.WaitOne(timeout))
            {
                return new BackgroundInstance(mutex);
            }
        }
        catch (AbandonedMutexException)
        {
            // The other process ended. This thread owns the mutex
            return new BackgroundInstance(mutex);
        }

        mutex.Dispose();

        return null;
    }

    /// <inheritdoc />
    /// <remarks>The mutex is released when the thread that acquired it ends.</remarks>
    public void Dispose()
    {
        _mutex.Dispose();
    }

    private static string CreateMutexName(string pipeName)
    {
        // On Linux and macOS, a local name is visible only in one terminal
        return OperatingSystem.IsWindows() ? $@"Local\{pipeName}" : $@"Global\{pipeName}";
    }
}
