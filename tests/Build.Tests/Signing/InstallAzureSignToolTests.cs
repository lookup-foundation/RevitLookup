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

using Build.Pipeline;
using Build.Pipeline.Signing;

namespace Build.Tests.Signing;

internal sealed class InstallAzureSignToolTests
{
    [Test]
    public async Task Execute_NoAzureKeyVault_SkipsSignaturesWithReason(CancellationToken cancellationToken)
    {
        // Arrange
        var recorder = new CommandRecorder(_ => CommandResult.Ok());

        // Act
        var result = await RunAsync(recorder, string.Empty, cancellationToken);

        // Assert
        await Assert.That(result.Status).IsEqualTo(ModuleStatus.Skipped);
        await Assert.That(result.SkipDecisionOrDefault!.Reason!).Contains("The files remain unsigned");
        await Assert.That(recorder.Commands).DoesNotContain(command => command.StartsWith("dotnet tool install AzureSignTool", StringComparison.Ordinal));
    }

    [Test]
    public async Task Execute_AzureKeyVault_InstallsTool(CancellationToken cancellationToken)
    {
        // Arrange
        var recorder = new CommandRecorder(_ => CommandResult.Ok());

        // Act
        await RunAsync(recorder, "https://contoso.vault.azure.net", cancellationToken);

        // Assert
        await Assert.That(recorder.Commands).Contains(command => command.StartsWith("dotnet tool install AzureSignTool", StringComparison.Ordinal));
    }

    private static async Task<IModuleResult> RunAsync(CommandRecorder recorder, string vaultUri, CancellationToken cancellationToken)
    {
        var builder = TestPipeline.CreateBuilder(recorder, new Dictionary<string, string?>
        {
            ["Signing:VaultUri"] = vaultUri
        });

        builder.AddStages(["compile"]);
        builder.AddModule<InstallAzureSignToolModule>();

        var summary = await builder.RunAsync(cancellationToken);

        return summary.Results.Single(result => result.Name == nameof(InstallAzureSignToolModule));
    }
}
