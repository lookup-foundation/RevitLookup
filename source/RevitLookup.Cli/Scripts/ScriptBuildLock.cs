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

using System.Security.Cryptography;
using System.Text;

namespace RevitLookup.Cli.Scripts;

/// <summary>
///     Prevents two builds of one script at the same time.
/// </summary>
/// <remarks>The SDK stores the state of a build in <see href="https://github.com/dotnet/sdk/blob/v10.0.115/src/Cli/dotnet/Commands/Run/VirtualProjectBuildingCommand.cs">one folder for each path of a script</see>. The second build fails if the first one writes to this folder.</remarks>
internal static class ScriptBuildLock
{
    /// <summary>
    ///     The time after which a canceled command ends its wait.
    /// </summary>
    /// <remarks>A person sees a reaction within 0.1 seconds as <see href="https://www.nngroup.com/articles/response-times-3-important-limits/">immediate</see>. .NET has no common wait for a named mutex and a token on Linux.</remarks>
    private static readonly TimeSpan CancellationInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>
    ///     Waits for the other commands that build a script and runs a build.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="scriptPath">The full path of the script.</param>
    /// <param name="build">The function that builds the script.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the wait for the other commands.</param>
    /// <returns>
    ///     A task that represents the asynchronous build.
    ///     The task result contains the result of <paramref name="build" />.
    /// </returns>
    public static Task<TResult> RunAsync<TResult>(string scriptPath, Func<Task<TResult>> build, CancellationToken cancellationToken)
    {
        // Only the thread that acquired a mutex can release it
        return Task.Factory.StartNew(() => Run(scriptPath, build, cancellationToken), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    private static TResult Run<TResult>(string scriptPath, Func<Task<TResult>> build, CancellationToken cancellationToken)
    {
        using var mutex = new Mutex(CreateName(scriptPath), new NamedWaitHandleOptions { CurrentSessionOnly = false, CurrentUserOnly = true });

        try
        {
            while (!mutex.WaitOne(CancellationInterval))
            {
                cancellationToken.ThrowIfCancellationRequested();
            }
        }
        catch (AbandonedMutexException)
        {
            // The process of the other command ended during its build. This thread owns the mutex
        }

        try
        {
            return build.Invoke().GetAwaiter().GetResult();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private static string CreateName(string scriptPath)
    {
        // Windows finds the same file for each case of the letters
        var path = OperatingSystem.IsWindows() ? scriptPath.ToUpperInvariant() : scriptPath;

        return $"RevitLookup.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)))}";
    }
}
