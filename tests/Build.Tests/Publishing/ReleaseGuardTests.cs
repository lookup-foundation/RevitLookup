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
using Build.Pipeline.Compilation;
using Build.Pipeline.Publishing;
using Build.Pipeline.Publishing.NuGet;
using Build.Pipeline.Publishing.Changelog;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModularPipelines;
using ModularPipelines.Exceptions;
using ModularPipelines.Options;
using TUnit.Assertions.Enums;

namespace Build.Tests.Publishing;

internal sealed class ReleaseGuardTests
{
    [Test]
    public async Task Publish_FailedTest_PublishesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        var versions = BuildSettings.Read<BuildOptions>(BuildOptions.ConfigurationSectionName).Versions;
        var recorder = new CommandRecorder(command => command switch
        {
            _ when command.StartsWith("git ", StringComparison.Ordinal) => null,
            _ when command.StartsWith("dotnet test ", StringComparison.Ordinal) => CommandResult.Fail(),
            _ => CommandResult.Ok()
        });

        var builder = TestPipeline.CreateBuilder(recorder, new Dictionary<string, string?>
        {
            ["Publish:Version"] = versions.Values.Last(),
            ["Publish:WinGetToken"] = "token",
            ["Signing:VaultUri"] = "https://contoso.vault.azure.net",
            ["Signing:TenantId"] = "tenant",
            ["Signing:ClientId"] = "client",
            ["Signing:ClientSecret"] = "secret",
            ["Signing:CertificateName"] = "certificate",
            ["NuGet:ApiKey"] = "key"
        });

        builder.ConfigureOptions(options => options with { FailureMode = FailureMode.ContinueOnFailure, ThrowOnPipelineFailure = false });
        builder.AddStages(["publish"]);

        // Act
        var summary = await builder.RunAsync(cancellationToken);

        // Assert
        var commands = recorder.Commands
            .Where(command => !command.StartsWith("dotnet tool install ", StringComparison.Ordinal))
            .Select(command => string.Join(' ', command.Split(' ').Take(2)));

        var publishingStatuses = summary.Results
            .Where(result => result.Name is nameof(PublishGithubModule) or nameof(PublishWinGetModule) or nameof(PublishNuGetPackageModule))
            .Select(result => result.Status);

        await Assert.That(commands).IsEquivalentTo([.. Enumerable.Repeat("dotnet build", versions.Count), "dotnet test"], CollectionOrdering.Matching).Because("the solution compiles for each version of Revit, and the failed test stops the release");
        await Assert.That(publishingStatuses).IsEquivalentTo([ModuleStatus.DependencyFailed, ModuleStatus.DependencyFailed, ModuleStatus.DependencyFailed]);
    }

    [Test]
    [Arguments("2027.0.99", "https://contoso.vault.azure.net", "key", "2027.0.99")]
    [Arguments("2027.0.4", "", "key", "VaultUri")]
    [Arguments("2027.0.4", "https://contoso.vault.azure.net", "", "ApiKey")]
    public async Task Publish_InvalidOptions_StartsNoStep(string version, string vaultUri, string apiKey, string invalidValue, CancellationToken cancellationToken)
    {
        // Arrange
        var recorder = new CommandRecorder(_ => CommandResult.Fail());
        var builder = TestPipeline.CreateBuilder(recorder, new Dictionary<string, string?>
        {
            ["Publish:Version"] = version,
            ["Signing:VaultUri"] = vaultUri,
            ["Signing:TenantId"] = "tenant",
            ["Signing:ClientId"] = "client",
            ["Signing:ClientSecret"] = "secret",
            ["Signing:CertificateName"] = "certificate",
            ["NuGet:ApiKey"] = apiKey
        });

        builder.AddStages(["publish"]);

        // Act
        async Task RunAsync() => await builder.RunAsync(cancellationToken);

        // Assert
        await Assert.That(RunAsync).Throws<OptionsValidationException>().WithMessageContaining(invalidValue);
        await Assert.That(recorder.Commands).IsEmpty();
    }

    [Test]
    [Arguments("2027.0.4", true)]
    [Arguments("2027.0.99", false)]
    public async Task GenerateChangelog_Release_RequiresSectionOfVersion(string version, bool isPublished, CancellationToken cancellationToken)
    {
        // Arrange
        var builder = TestPipeline.CreateBuilder(new CommandRecorder(_ => null), new Dictionary<string, string?>
        {
            ["Publish:Version"] = version
        });

        builder.Services.AddOptions<BuildOptions>().Bind(builder.Configuration.GetSection(BuildOptions.ConfigurationSectionName));
        builder.Services.AddOptions<PublishOptions>().Bind(builder.Configuration.GetSection(PublishOptions.ConfigurationSectionName));
        builder.AddModule<GenerateChangelogModule>();

        // Act
        async Task RunAsync() => await builder.RunAsync(cancellationToken);

        // Assert
        if (isPublished)
        {
            await Assert.That(RunAsync).ThrowsNothing();
        }
        else
        {
            await Assert.That(RunAsync).Throws<PipelineException>().WithMessageContaining("has no section of this version");
        }
    }

    [Test]
    [Arguments("2027.0.4\n", 0, true)]
    [Arguments("2027.0.4-preview.1\n", 0, false)]
    [Arguments("", 0, false)]
    [Arguments("2027.0.4\n", 1, false)]
    public async Task ReleaseCommitRequirement_CurrentCommit_RequiresTagInReleaseBranch(string tags, int ancestorExitCode, bool isAllowed, CancellationToken cancellationToken)
    {
        // Arrange
        var recorder = new CommandRecorder(command => command switch
        {
            _ when command.StartsWith("git tag ", StringComparison.Ordinal) => CommandResult.Ok(tags),
            _ when command.StartsWith("git merge-base ", StringComparison.Ordinal) => ancestorExitCode == 0 ? CommandResult.Ok() : CommandResult.Fail(ancestorExitCode),
            _ => null
        });

        var builder = TestPipeline.CreateBuilder(recorder, new Dictionary<string, string?>
        {
            ["Publish:Version"] = "2027.0.4"
        });

        builder.Services.AddOptions<PublishOptions>().Bind(builder.Configuration.GetSection(PublishOptions.ConfigurationSectionName));
        builder.AddRequirement<ReleaseCommitRequirement>();
        builder.AddModule<ResolveConfigurationsModule>();

        // Act
        async Task RunAsync() => await builder.RunAsync(cancellationToken);

        // Assert
        if (isAllowed)
        {
            await Assert.That(RunAsync).ThrowsNothing();
        }
        else
        {
            await Assert.That(RunAsync).Throws<RequirementNotMetException>();
        }
    }
}
