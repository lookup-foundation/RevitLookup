using Build.Pipeline.Compilation;
using Build.Pipeline.Packaging;
using Build.Pipeline.Packaging.NuGet;
using Build.Pipeline.Publishing;
using Build.Pipeline.Publishing.NuGet;
using Build.Pipeline.Signing;
using Build.Pipeline.Signing.Vault;
using Build.Pipeline.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModularPipelines.Requirements;

namespace Build.Pipeline;

/// <summary>
///     Provides extension methods for <see cref="PipelineBuilder" /> to add the stages of the build pipeline.
/// </summary>
public static class PipelineRegistration
{
    private const string CompileStage = "compile";
    private const string TestStage = "test";
    private const string PackStage = "pack";
    private const string PublishStage = "publish";

    /// <summary>
    ///     Defines extensions for <see cref="PipelineBuilder" />.
    /// </summary>
    /// <param name="builder">The builder of the pipeline.</param>
    extension(PipelineBuilder builder)
    {
        /// <summary>
        ///     Adds the steps and the options of the specified stages to the pipeline.
        /// </summary>
        /// <param name="stages">The names of the stages. An empty list selects the compilation.</param>
        /// <returns>The <see cref="PipelineBuilder" /> for chaining.</returns>
        /// <remarks>A step adds the steps that it depends on. The <c>publish</c> stage therefore compiles, tests, packs, and signs the release.</remarks>
        public PipelineBuilder AddStages(string[] stages)
        {
            builder.AddStageOptions();

            if (stages.Length == 0 || stages.Contains(CompileStage))
            {
                builder.AddModule<CompileProjectsModule>();
            }

            if (stages.Contains(TestStage))
            {
                builder.AddModule<TestProjectsModule>();
            }

            if (stages.Contains(PackStage))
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

            if (stages.Contains(PublishStage))
            {
                builder.AddReleaseOptionsValidation();
                builder.AddModule<PublishGithubModule>();
                builder.AddModule<PublishWinGetModule>();
                builder.AddModule<PublishNuGetPackageModule>();
            }

            return builder;
        }

        /// <summary>
        ///     Adds the conditions that the computer and the commit satisfy before the first step of the specified stages starts.
        /// </summary>
        /// <param name="stages">The names of the stages.</param>
        /// <returns>The <see cref="PipelineBuilder" /> for chaining.</returns>
        public PipelineBuilder AddStageRequirements(string[] stages)
        {
            if (stages.Contains(PackStage) || stages.Contains(PublishStage))
            {
                builder.AddRequirement(Require.Windows("Cannot create the installers on this operating system. The WiX Toolset and the Native AOT compilation for win-x64 require Windows. Run the stage on Windows."));
            }

            if (stages.Contains(PublishStage))
            {
                builder.AddRequirement<ReleaseCommitRequirement>();
            }

            return builder;
        }

        /// <summary>
        ///     Adds the options that every stage validates.
        /// </summary>
        private void AddStageOptions()
        {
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
        }

        /// <summary>
        ///     Adds the validation of the options that only a release requires.
        /// </summary>
        private void AddReleaseOptionsValidation()
        {
            builder.Services.AddOptionsWithValidateOnStart<PublishOptions>();
            builder.Services.AddSingleton<IValidateOptions<PublishOptions>, PublishOptionsValidator>();
            builder.Services.AddSingleton<IValidateOptions<PublishOptions>, ReleaseVersionValidator>();

            builder.Services.AddOptionsWithValidateOnStart<SigningOptions>();
            builder.Services.AddSingleton<IValidateOptions<SigningOptions>, SigningOptionsValidator>();

            builder.Services.AddOptionsWithValidateOnStart<NuGetOptions>();
            builder.Services.AddSingleton<IValidateOptions<NuGetOptions>, NuGetOptionsValidator>();
        }
    }
}
