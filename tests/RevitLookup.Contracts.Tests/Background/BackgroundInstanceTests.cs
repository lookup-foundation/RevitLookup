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

using RevitLookup.Contracts.Background;

namespace RevitLookup.Contracts.Tests.Background;

internal sealed class BackgroundInstanceTests
{
    private readonly string _pipeName = $"RevitLookup.Tests.{Guid.NewGuid():N}";

    [Test]
    public async Task Exists_AcquiredInstance_ReturnsTrueUntilThreadEnds()
    {
        // Arrange
        var existsBefore = BackgroundInstance.Exists(_pipeName);
        var existsDuring = false;

        // Act
        RunOnThread(() =>
        {
            using var instance = BackgroundInstance.Acquire(_pipeName, TimeSpan.Zero);
            existsDuring = instance is not null && BackgroundInstance.Exists(_pipeName);
        });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(existsBefore).IsFalse();
            await Assert.That(existsDuring).IsTrue();
            await Assert.That(BackgroundInstance.Exists(_pipeName)).IsFalse();
        }
    }

    [Test]
    public async Task Acquire_SecondInstance_ReturnsNull()
    {
        // Arrange
        BackgroundInstance? secondInstance = null;

        // Act
        RunOnThread(() =>
        {
            using var instance = BackgroundInstance.Acquire(_pipeName, TimeSpan.Zero);
            RunOnThread(() => secondInstance = BackgroundInstance.Acquire(_pipeName, TimeSpan.Zero));
        });

        // Assert
        await Assert.That(secondInstance).IsNull();
    }

    private static void RunOnThread(ThreadStart action)
    {
        var thread = new Thread(action);
        thread.Start();
        thread.Join();
    }
}
