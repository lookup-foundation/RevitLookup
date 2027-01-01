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

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Logging;
using TUnit.Core.Enums;

namespace RevitLookup.ServiceDefaults.Tests.Logging;

internal sealed class FileLoggerProviderTests : IDisposable
{
    private readonly ProductFolderOptions _folders;
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.ServiceDefaults.Tests", Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero));

    public FileLoggerProviderTests()
    {
        _folders = new ProductFolderOptions { RoamingDataPath = _path, LocalDataPath = _path };
    }

    [Test]
    public async Task Log_Exception_WritesRecordBeforeReturn(CancellationToken cancellationToken)
    {
        // Arrange
        using var provider = new FileLoggerProvider("Desktop", _folders, _timeProvider);
        var logger = provider.CreateLogger("Windows");

        // Act
        logger.LogError(new InvalidOperationException("The window has no content."), "The window could not be opened");

        // Assert
        var log = await ReadAsync(GetFiles().Single(), cancellationToken);

        await Assert.That(log).StartsWith("2026-12-28T09:30:00.0000000+00:00 [Error] Windows: The window could not be opened");
        await Assert.That(log).Contains("System.InvalidOperationException: The window has no content.");
    }

    [Test]
    public async Task Log_ManyRecords_LimitsFiles(CancellationToken cancellationToken)
    {
        // Arrange
        using var provider = new FileLoggerProvider("Desktop", _folders, _timeProvider);
        var logger = provider.CreateLogger("Windows");
        var message = new string('a', 1024 * 1024);

        // Act
        for (var index = 0; index < 75; index++)
        {
            logger.LogInformation("{Index} {Message}", index, message);
        }

        // Assert
        var files = GetFiles();
        var lastFile = files.MaxBy(file => file.Name)!;

        await Assert.That(files).Count().IsEqualTo(5);
        await Assert.That(files.Sum(file => file.Length)).IsLessThan(56 * 1024 * 1024);
        await Assert.That(await ReadAsync(lastFile, cancellationToken)).Contains(" 74 aaa");
    }

    [Test]
    public async Task Log_FilesOlderThanWeek_DeletesThem()
    {
        // Arrange
        var folder = Directory.CreateDirectory(Path.Combine(_path, "Logs"));
        var expiredFile = Path.Combine(folder.FullName, "Desktop-20261201-120000-1.0.log");
        var recentFile = Path.Combine(folder.FullName, "Desktop-20261227-120000-1.0.log");
        await File.WriteAllTextAsync(expiredFile, string.Empty);
        await File.WriteAllTextAsync(recentFile, string.Empty);
        File.SetLastWriteTimeUtc(expiredFile, _timeProvider.GetUtcNow().UtcDateTime.AddDays(-7).AddSeconds(-1));
        File.SetLastWriteTimeUtc(recentFile, _timeProvider.GetUtcNow().UtcDateTime.AddDays(-7).AddSeconds(1));
        using var provider = new FileLoggerProvider("Desktop", _folders, _timeProvider);

        // Act
        provider.CreateLogger("Windows").LogInformation("Connected");

        // Assert
        await Assert.That(File.Exists(expiredFile)).IsFalse();
        await Assert.That(File.Exists(recentFile)).IsTrue();
    }

    [Test]
    public async Task Log_DisposedProvider_CreatesNoFile()
    {
        // Arrange
        var provider = new FileLoggerProvider("Desktop", _folders, _timeProvider);
        var logger = provider.CreateLogger("Windows");
        provider.Dispose();

        // Act
        logger.LogInformation("The connection is closed");

        // Assert
        await Assert.That(Directory.Exists(_path)).IsFalse();
    }

    [Test]
    public async Task Log_FolderIsNotWritable_Continues()
    {
        // Arrange
        Directory.CreateDirectory(_path);
        await File.WriteAllTextAsync(Path.Combine(_path, "Logs"), string.Empty);
        using var provider = new FileLoggerProvider("Desktop", _folders, _timeProvider);
        var logger = provider.CreateLogger("Windows");

        // Act & Assert
        await Assert.That(() => logger.LogInformation("Connected")).ThrowsNothing();
    }

    [Test]
    [RunOn(OS.Linux)]
    public async Task Log_FullDisk_ClosesFileAfterEachRecord()
    {
        // Arrange
        const string fullDevice = "/dev/full";
        var folder = Directory.CreateDirectory(Path.Combine(_path, "Logs"));
        File.CreateSymbolicLink(Path.Combine(folder.FullName, $"Desktop-20261228-093000-{Environment.ProcessId}.0.log"), fullDevice);
        var provider = new FileLoggerProvider("Desktop", _folders, _timeProvider);
        var logger = provider.CreateLogger("Windows");

        // Act
        for (var index = 0; index < 10; index++)
        {
            logger.LogInformation("Connected");
        }

        // Assert
        var openFiles = new DirectoryInfo("/proc/self/fd").GetFiles().Count(static file => file.LinkTarget == fullDevice);
        await Assert.That(openFiles).IsEqualTo(0);
        await Assert.That(provider.Dispose).ThrowsNothing();
    }

    public void Dispose()
    {
        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    private FileInfo[] GetFiles()
    {
        return new DirectoryInfo(Path.Combine(_path, "Logs")).GetFiles();
    }

    private static async Task<string> ReadAsync(FileInfo file, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);

        return await reader.ReadToEndAsync(cancellationToken);
    }
}
