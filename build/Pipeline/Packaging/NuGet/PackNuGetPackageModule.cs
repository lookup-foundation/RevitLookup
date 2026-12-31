using System.IO.Compression;
using System.Reflection.PortableExecutable;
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
            if (isSigned)
            {
                await VerifySignatureAsync(package, $"{project.NameWithoutExtension}.dll", cancellationToken);
            }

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
    private static DotNetPackOptions CreateOptions(FilePath project, AddinVersion addin, string version, FolderPath packageFolder)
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

    /// <summary>
    ///     Verifies that the library in the package has an Authenticode signature.
    /// </summary>
    /// <remarks>A feed accepts each version once. A package without the signature can't be replaced.</remarks>
    /// <exception cref="InvalidOperationException">The library has no signature.</exception>
    private static async Task VerifySignatureAsync(FilePath package, string libraryName, CancellationToken cancellationToken)
    {
        await using var archive = await ZipFile.OpenReadAsync(package.Path, cancellationToken);
        await using var library = await archive.Entries.Single(entry => entry.Name == libraryName).OpenAsync(cancellationToken);
        using var libraryContent = new MemoryStream();
        await library.CopyToAsync(libraryContent, cancellationToken);
        libraryContent.Position = 0;

        using var assembly = new PEReader(libraryContent);
        if (assembly.PEHeaders.PEHeader!.CertificateTableDirectory.Size == 0)
        {
            throw new InvalidOperationException($"Cannot pack the descriptors. The library in '{package.Name}' has no signature. Check that the pack command takes the library that the signing step signed.");
        }
    }
}
