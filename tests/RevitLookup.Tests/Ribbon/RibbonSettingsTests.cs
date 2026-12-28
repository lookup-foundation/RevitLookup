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
using RevitLookup.Ribbon;

namespace RevitLookup.Tests.Ribbon;

internal sealed class RibbonSettingsTests : IDisposable
{
    private const string EnabledSettings = """{ "theme": 1, "hasModifyTabButton": true }""";

    private readonly string _directoryPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Tests.{Guid.NewGuid():N}");
    private readonly string _filePath;

    public RibbonSettingsTests()
    {
        _filePath = Path.Combine(_directoryPath, "Settings", "General.json");
    }

    public void Dispose()
    {
        RunWhileSettingsRead(() => Directory.Delete(_directoryPath, recursive: true));
    }

    [Test]
    public async Task HasModifyTabButton_MissingFile_IsFalse()
    {
        // Act
        using var settings = new RibbonSettings(_filePath, NullLogger.Instance);

        // Assert
        await Assert.That(settings.HasModifyTabButton).IsFalse();
    }

    [Test]
    [Arguments(EnabledSettings, true)]
    [Arguments("""{ "hasModifyTabButton": false }""", false)]
    [Arguments("""{ "theme": 1 }""", false)]
    [Arguments("[]", false)]
    [Arguments("""{ "hasModifyTabButton": tr""", false)]
    [Arguments("", false)]
    public async Task HasModifyTabButton_ExistingFile_ReturnsItsValue(string json, bool expectedValue)
    {
        // Arrange
        Write(json);

        // Act
        using var settings = new RibbonSettings(_filePath, NullLogger.Instance);

        // Assert
        await Assert.That(settings.HasModifyTabButton).IsEqualTo(expectedValue);
    }

    [Test]
    public async Task Changed_WindowWritesFile_IsRaisedAfterEachChange(CancellationToken cancellationToken)
    {
        // Arrange
        using var settings = new RibbonSettings(_filePath, NullLogger.Instance);

        // Assert
        await AssertChangeAsync(settings, EnabledSettings, expectedValue: true, cancellationToken);
        await AssertChangeAsync(settings, "{ }", expectedValue: false, cancellationToken);
    }

    [Test]
    public async Task HasModifyTabButton_FileDamagedLater_ReturnsLastValue(CancellationToken cancellationToken)
    {
        // Arrange
        Write(EnabledSettings);
        using var settings = new RibbonSettings(_filePath, NullLogger.Instance);
        var changeCount = 0;
        settings.Changed += (_, _) => changeCount++;

        // Act
        Write("{");

        // Assert
        await AssertChangeAsync(settings, """{ "hasModifyTabButton": false }""", expectedValue: false, cancellationToken);
        await Assert.That(changeCount).IsEqualTo(1).Because("only the last file contains another value");
    }

    private async Task AssertChangeAsync(RibbonSettings settings, string json, bool expectedValue, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        settings.Changed += OnSettingsChanged;

        Write(json);
        await completion.Task.WaitAsync(cancellationToken);
        settings.Changed -= OnSettingsChanged;

        await Assert.That(settings.HasModifyTabButton).IsEqualTo(expectedValue);

        return;

        void OnSettingsChanged(object? sender, EventArgs eventArgs)
        {
            completion.TrySetResult(true);
        }
    }

    // The window replaces the file in the same way
    private void Write(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

        var temporaryPath = $"{_filePath}.tmp";
        File.WriteAllText(temporaryPath, json);
        RunWhileSettingsRead(() => File.Move(temporaryPath, _filePath, overwrite: true));
    }

    // Windows rejects a replacement and a deletion of a file that another handle reads
    private static void RunWhileSettingsRead(Action action)
    {
        var isCompleted = SpinWait.SpinUntil(() =>
        {
            try
            {
                action.Invoke();
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }, TimeSpan.FromSeconds(30));

        if (!isCompleted)
        {
            throw new TimeoutException("The settings read the file longer than 30 seconds.");
        }
    }
}
