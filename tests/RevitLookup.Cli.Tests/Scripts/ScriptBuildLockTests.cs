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

using RevitLookup.Cli.Scripts;

namespace RevitLookup.Cli.Tests.Scripts;

internal sealed class ScriptBuildLockTests
{
    [Test]
    public async Task Run_CanceledDuringOtherBuild_EndsBeforeIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var script = new ScriptFile("""Console.WriteLine("Started");""");
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var otherBuildStart = new TaskCompletionSource();
        var otherBuildEnd = new TaskCompletionSource<bool>();
        var otherBuild = ScriptBuildLock.RunAsync(script.Path, () =>
        {
            otherBuildStart.SetResult();

            return otherBuildEnd.Task;
        }, cancellationToken);

        await otherBuildStart.Task.WaitAsync(cancellationToken);
        var isStarted = false;

        // Act
        var build = ScriptBuildLock.RunAsync(script.Path, () => Task.FromResult(isStarted = true), cancellation.Token);
        await cancellation.CancelAsync();

        // Assert
        await Assert.That(async () => await build.WaitAsync(cancellationToken)).Throws<OperationCanceledException>();
        otherBuildEnd.SetResult(true);
        await otherBuild;
        await Assert.That(isStarted).IsFalse();
    }
}
