using Build.Pipeline;
using Build.Pipeline.Compilation;
using Build.Pipeline.Packaging;
using Build.Pipeline.Packaging.NuGet;
using Build.Pipeline.Publishing;
using Build.Pipeline.Publishing.NuGet;
using Build.Pipeline.Signing;
using Build.Pipeline.Signing.Vault;
using Build.Pipeline.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModularPipelines.Requirements;

var builder = Pipeline.CreateBuilder(args);

builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddOptionsWithValidateOnStart<BuildOptions>().Bind(builder.Configuration.GetSection(BuildOptions.ConfigurationSectionName));
builder.Services.AddSingleton<IValidateOptions<BuildOptions>, BuildOptionsValidator>();
builder.Services.AddSingleton<IValidateOptions<BuildOptions>, BuildVersionsValidator>();

builder.Services.AddOptionsWithValidateOnStart<InstallerOptions>().Bind(builder.Configuration.GetSection(InstallerOptions.ConfigurationSectionName));
builder.Services.AddSingleton<IValidateOptions<InstallerOptions>, UpgradeCodesValidator>();

builder.Services.AddOptionsWithValidateOnStart<BundleOptions>().Bind(builder.Configuration.GetSection(BundleOptions.ConfigurationSectionName));
builder.Services.AddSingleton<IValidateOptions<BundleOptions>, BundleOptionsValidator>();

builder.Services.AddOptions<PublishOptions>().Bind(builder.Configuration.GetSection(PublishOptions.ConfigurationSectionName));
builder.Services.AddOptions<SigningOptions>().Bind(builder.Configuration.GetSection(SigningOptions.ConfigurationSectionName));
builder.Services.AddOptions<NuGetOptions>().Bind(builder.Configuration.GetSection(NuGetOptions.ConfigurationSectionName));

if (args.Length == 0 || args.Contains("compile"))
{
    builder.AddModule<CompileProjectsModule>();
}

if (args.Contains("test"))
{
    builder.AddModule<TestProjectsModule>();
}

if (args.Contains("pack"))
{
    builder.AddModule<CleanProjectsModule>();
    builder.AddModule<TestInstallersModule>();
    builder.AddModule<SignAssembliesModule>();
    builder.AddModule<CreateInstallersModule>();
    builder.AddModule<SignInstallersModule>();
    builder.AddModule<CreateBundleModule>();
    builder.AddModule<PackNuGetPackageModule>();
    builder.AddModule<TestNuGetPackageModule>();
}

if (args.Contains("pack") || args.Contains("publish"))
{
    builder.AddRequirement(Require.Windows("Cannot create the installers on this operating system. The WiX Toolset and the Native AOT compilation for win-x64 require Windows. Run the stage on Windows."));
}

// A module adds the modules that it depends on: a release compiles, tests, packs, and signs
if (args.Contains("publish"))
{
    builder.Services.AddOptionsWithValidateOnStart<PublishOptions>();
    builder.Services.AddSingleton<IValidateOptions<PublishOptions>, PublishOptionsValidator>();
    builder.Services.AddSingleton<IValidateOptions<PublishOptions>, ReleaseVersionValidator>();

    builder.Services.AddOptionsWithValidateOnStart<SigningOptions>();
    builder.Services.AddSingleton<IValidateOptions<SigningOptions>, SigningOptionsValidator>();

    builder.Services.AddOptionsWithValidateOnStart<NuGetOptions>();
    builder.Services.AddSingleton<IValidateOptions<NuGetOptions>, NuGetOptionsValidator>();

    builder.AddRequirement<ReleaseCommitRequirement>();
    builder.AddModule<PublishGithubModule>();
    builder.AddModule<PublishWinGetModule>();
    builder.AddModule<PublishNuGetPackageModule>();
}

await builder.RunAsync();
