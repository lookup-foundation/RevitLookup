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

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using RevitLookup.Contracts.Updates;
using RevitLookup.Updates.Installation;

namespace RevitLookup.Updates.Tests.Installation;

internal sealed class UpdateStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.").FullName;

    [Test]
    public async Task ReadRecord_WrittenRecord_ReturnsSameValues()
    {
        // Arrange
        var store = new UpdateStore(_folder, NullLogger.Instance);
        var record = new UpdateRecord
        {
            IsInstallationRequested = true,
            FailureCount = 2,
            Failure = new UpdateFailure { Step = UpdateStep.Installation, Cause = UpdateFailureCause.Installer, Code = 1603, CanRetry = true },
            CheckedAt = new DateTimeOffset(2026, 12, 29, 9, 12, 0, TimeSpan.Zero)
        };

        // Act
        store.WriteRecord(record);

        // Assert
        await Assert.That(store.ReadRecord()).IsEqualTo(record);
        await Assert.That(Directory.GetFiles(_folder)).HasSingleItem();
    }

    [Test]
    [Arguments("")]
    [Arguments("{")]
    [Arguments("[]")]
    public async Task ReadRecord_DamagedFile_ReturnsEmptyRecord(string content, CancellationToken cancellationToken)
    {
        // Arrange
        var store = new UpdateStore(_folder, NullLogger.Instance);
        await File.WriteAllTextAsync(Path.Combine(_folder, "update.json"), content, cancellationToken);

        // Assert
        await Assert.That(store.ReadRecord()).IsEqualTo(new UpdateRecord());
    }

    [Test]
    public async Task WriteRecord_RejectedWrite_LogsCause()
    {
        // Arrange
        var logger = new FakeLogger();
        var store = new UpdateStore(_folder, logger);
        Directory.CreateDirectory(Path.Combine(_folder, "update.json"));

        // Act
        store.WriteRecord(new UpdateRecord { FailureCount = 2 });

        // Assert
        var record = logger.Collector.GetSnapshot().Single();
        await Assert.That(record.Message).IsEqualTo("The write of the update file update.json failed");
        await Assert.That(record.Exception).IsNotNull();
    }

    [Test]
    public async Task TakeResult_WrittenResult_ReturnsItOnce()
    {
        // Arrange
        var store = new UpdateStore(_folder, NullLogger.Instance);
        store.WriteResult(new InstallationResult { ExitCode = 1603 });

        // Act
        var result = store.TakeResult();
        var nextResult = store.TakeResult();

        // Assert
        await Assert.That(result).IsEqualTo(new InstallationResult { ExitCode = 1603 });
        await Assert.That(nextResult).IsNull();
    }

    [Test]
    public async Task TakeResult_MissingFolder_LogsNoWarning()
    {
        // Arrange
        var logger = new FakeLogger();
        var store = new UpdateStore(Path.Combine(_folder, "2027"), logger);

        // Act
        var result = store.TakeResult();

        // Assert
        await Assert.That(result).IsNull();
        await Assert.That(logger.Collector.GetSnapshot()).IsEmpty().Because("the folder is absent until the first write");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }
}
