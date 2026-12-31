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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Cli.Background;
using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Sessions;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Cli.Tests;

/// <summary>
///     Runs the background process on a thread of the test and connects emulated Revit processes to it.
/// </summary>
internal sealed class TestTable : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
    private readonly ProductFolders _folders;
    private readonly IHost _host;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly List<TestRevit> _openRevits = [];
    private readonly Thread _thread;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TestTable" /> class.
    /// </summary>
    /// <param name="updates">The update of RevitLookup, or <see langword="null" /> for a background process without updates.</param>
    /// <param name="revitVersion">The version of Revit, or <see langword="null" /> for a version that no other test uses.</param>
    /// <param name="configure">The action that replaces the services of the background process, or <see langword="null" /> to preserve them.</param>
    public TestTable(UpdateService? updates = null, string? revitVersion = null, Action<IServiceCollection>? configure = null)
    {
        RevitVersion = revitVersion ?? CreateVersion();
        _folders = new ProductFolders { RoamingPath = _folder.FullName, LocalPath = _folder.FullName };

        var product = updates is null ? null : new InstalledProduct(ReleaseCatalog.FirstVersion, InstallationKind.SingleUser);
        var builder = BackgroundHost.CreateBuilder(RevitVersion, product, BuildEnvironment.Name);
        builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(TimeProvider));
        builder.Services.Replace(ServiceDescriptor.Singleton(_folders));

        if (updates is not null)
        {
            builder.Services.Replace(ServiceDescriptor.Singleton(updates));
        }

        configure?.Invoke(builder.Services);

        _host = builder.Build();
        _lifetime = _host.Services.GetRequiredService<IHostApplicationLifetime>();

        _thread = new Thread(Run) { IsBackground = true };
        _thread.Start();
    }

    /// <summary>
    ///     Gets the version of Revit.
    /// </summary>
    public string RevitVersion { get; }

    /// <summary>
    ///     Gets the clock of the background process.
    /// </summary>
    public FakeTimeProvider TimeProvider { get; } = new();

    /// <summary>
    ///     Gets a value indicating whether the background process runs.
    /// </summary>
    public bool IsRunning => _thread.IsAlive;

    /// <summary>
    ///     Creates a version that no other test uses.
    /// </summary>
    /// <returns>The version.</returns>
    public static string CreateVersion()
    {
        return $"{Guid.NewGuid():N}";
    }

    /// <summary>
    ///     Opens a Revit and waits until the table contains its row.
    /// </summary>
    /// <param name="processId">The identifier of the process in the table.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="year">The year of the emulated Revit, or <see langword="null" /> for the latest one.</param>
    /// <param name="revitClock">The clock of the emulated Revit, or <see langword="null" /> for the clock of the operating system.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the emulated Revit.
    /// </returns>
    public async Task<TestRevit> OpenRevitAsync(int processId, CancellationToken cancellationToken, int? year = null, TimeProvider? revitClock = null)
    {
        await WaitAsync(() => BackgroundInstance.Exists(BackgroundPipeName.Create(RevitVersion)), cancellationToken);

        var revit = new TestRevit(RevitVersion, processId, CliExecutable.Path, TimeProvider, NullLogger.Instance, year, revitClock);
        _openRevits.Add(revit);
        await WaitForSessionsAsync(RevitVersion, sessions => sessions.Any(session => session.ProcessId == processId), cancellationToken);

        return revit;
    }

    /// <summary>
    ///     Runs a command in the process of the test.
    /// </summary>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the exit code and the output.
    /// </returns>
    public Task<CommandResult> RunAsync(string[] arguments, CancellationToken cancellationToken)
    {
        return RunAsync([RevitVersion], arguments, cancellationToken);
    }

    /// <summary>
    ///     Runs a command in the process of the test.
    /// </summary>
    /// <param name="revitVersions">The versions that the program finds.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the exit code and the output.
    /// </returns>
    public static async Task<CommandResult> RunAsync(IReadOnlyList<string> revitVersions, string[] arguments, CancellationToken cancellationToken)
    {
        await using var output = new StringWriter();
        await using var error = new StringWriter();
        var exitCode = await CommandLine.RunAsync(arguments, new RevitConnector(() => revitVersions, System.TimeProvider.System), output, error, TextWriter.Null, cancellationToken);

        return new CommandResult(exitCode, output.ToString(), error.ToString());
    }

    /// <summary>
    ///     Waits until the table has the expected rows.
    /// </summary>
    /// <param name="revitVersion">The version of Revit.</param>
    /// <param name="isExpected">The function that checks the rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous wait.</returns>
    public static Task WaitForSessionsAsync(string revitVersion, Func<IReadOnlyList<OpenSession>, bool> isExpected, CancellationToken cancellationToken)
    {
        var connector = new RevitConnector(() => [revitVersion], System.TimeProvider.System);

        return WaitAsync(async () => isExpected((await connector.GetSessionsAsync(selectedVersion: null, cancellationToken))[0].Sessions), cancellationToken);
    }

    /// <summary>
    ///     Waits until a condition is met.
    /// </summary>
    /// <param name="isMet">The function that checks the condition.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous wait.</returns>
    public static Task WaitAsync(Func<bool> isMet, CancellationToken cancellationToken)
    {
        return WaitAsync(() => Task.FromResult(isMet()), cancellationToken);
    }

    /// <summary>
    ///     Advances the clock in short steps and determines whether the background process ends.
    /// </summary>
    /// <param name="duration">The time to advance.</param>
    /// <returns><see langword="true" /> if the background process ends; otherwise, <see langword="false" />.</returns>
    public bool EndsWithin(TimeSpan duration)
    {
        const int stepCount = 100;

        for (var index = 0; index < stepCount; index++)
        {
            TimeProvider.Advance(duration / stepCount);

            if (_thread.Join(TimeSpan.FromMilliseconds(1)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Stops the background process and waits for its end.
    /// </summary>
    public void Stop()
    {
        _lifetime.StopApplication();
        _thread.Join();
    }

    /// <summary>
    ///     Reads the log file of the stopped background process.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the text of the file.
    /// </returns>
    public Task<string> ReadLogAsync(CancellationToken cancellationToken)
    {
        return File.ReadAllTextAsync(Directory.GetFiles(_folders.LogPath, "Background-*.log").Single(), cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var revit in _openRevits)
        {
            revit.Dispose();
        }

        Stop();
        _host.Dispose();
        _folder.Delete(recursive: true);
    }

    private void Run()
    {
        try
        {
            BackgroundHost.Run(RevitVersion, _host);
        }
        catch (OperationCanceledException)
        {
            // The test ends before the start of the host
        }
    }

    private static async Task WaitAsync(Func<Task<bool>> isMet, CancellationToken cancellationToken)
    {
        while (!await isMet())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }
}
