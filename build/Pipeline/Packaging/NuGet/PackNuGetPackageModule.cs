using Build.Pipeline.Compilation.Revit;
using Build.Pipeline.Signing;
using Build.Pipeline.Signing.Vault;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
using Sourcy.DotNet;

namespace Build.Pipeline.Packaging.NuGet;

/// <summary>
///     Represents the pipeline step that packs the library of the descriptors into a NuGet package for each supported version of Revit.
/// </summary>
/// <param name="buildOptions">The options that locate the output directory.</param>
/// <param name="signingOptions">The options that contain the Azure Key Vault if the pipeline signs the library.</param>
/// <remarks>The step packs the library that <see cref="PublishAddinModule" /> compiles. When the pipeline signs the release, the package contains the signed library.</remarks>
[DependsOn<ResolveVersioningModule>]
[DependsOn<PublishAddinModule>]
[DependsOn<SignAssembliesModule>(Optional = true)]
public sealed class PackNuGetPackageModule(IOptions<BuildOptions> buildOptions, IOptions<SigningOptions> signingOptions) : Module<FilePath[]>
{
    /// <inheritdoc />
    protected override async Task<FilePath[]> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var project = new FilePath(Projects.RevitLookup_Descriptors.FullName);
        var packageFolder = repository.Root
            .CreateFolder(buildOptions.Value.OutputDirectory)
            .CreateFolder("packages");

        var isSigned = !string.IsNullOrWhiteSpace(signingOptions.Value.VaultUri);
        var packages = new List<FilePath>();

        foreach (var addin in versioning.Addins)
        {
            var version = versioning.GetPackageVersion(addin);
            await context.RunSubModuleAsync(addin.Configuration, token => context.Tools.DotNet.PackAsync(CreateOptions(project, addin, version, packageFolder), cancellationToken: token), cancellationToken);

            var package = packageFolder.GetFile($"{project.NameWithoutExtension}.{version}.nupkg");
            DescriptorsPackage.Read(package.Path).Verify(version, addin.RevitVersion, isSigned);

            packages.Add(package);
            context.Summary.KeyValue("Artifacts", "NuGet package", package.Path);
        }

        return [.. packages];
    }

    /// <summary>
    ///     Creates the options of the command that packs the compiled library in the specified configuration.
    /// </summary>
    /// <remarks>
    ///     The property <c>NoBuild</c> selects the compiled library.
    ///     The option <c>--no-build</c> also skips the restore, and the assets file on the disk belongs to the last compiled configuration.
    /// </remarks>
    internal static DotNetPackOptions CreateOptions(FilePath project, AddinVersion addin, string version, FolderPath packageFolder)
    {
        return new DotNetPackOptions
        {
            ProjectSolution = project.Path,
            Configuration = addin.Configuration,
            Output = packageFolder.Path,
            Properties =
            [
                ("NoBuild", "true"),
                ("PackageVersion", version)
            ]
        };
    }
}
