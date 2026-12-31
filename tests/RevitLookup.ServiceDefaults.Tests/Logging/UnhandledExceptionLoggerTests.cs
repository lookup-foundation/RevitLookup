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

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Logging;

namespace RevitLookup.ServiceDefaults.Tests.Logging;

internal sealed class UnhandledExceptionLoggerTests
{
    [Test]
    public async Task Start_FailedTaskWithoutObserver_WritesException(CancellationToken cancellationToken)
    {
        // Arrange
        var folders = new ProductFolders { RoamingPath = Path.GetTempPath(), LocalPath = Path.Combine(Path.GetTempPath(), "RevitLookup.ServiceDefaults.Tests", Guid.NewGuid().ToString("N")) };
        var message = $"The comparison {Guid.NewGuid():N} has no members.";
        using var provider = new FileLoggerProvider("Desktop", folders, TimeProvider.System);
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(provider));
        var logger = new UnhandledExceptionLogger(factory.CreateLogger<UnhandledExceptionLogger>());

        // Act
        await logger.StartAsync(cancellationToken);
        FailTask(message);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        await logger.StopAsync(cancellationToken);
        provider.Dispose();

        // Assert
        var file = Directory.EnumerateFiles(folders.LocalPath, "*", SearchOption.AllDirectories).Single();
        await Assert.That(await File.ReadAllTextAsync(file, cancellationToken)).Contains("[Error] RevitLookup.ServiceDefaults.Logging.UnhandledExceptionLogger: Task failed with an unobserved exception").And.Contains(message);
        Directory.Delete(folders.LocalPath, recursive: true);
    }

    // A local variable of the test would prevent the collection of the task
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FailTask(string message)
    {
        _ = Task.FromException(new InvalidOperationException(message));
    }
}
