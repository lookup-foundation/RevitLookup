using System.Text.Json;
using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Compilation.Revit;
using Build.Pipeline.Testing;
using Build.Pipeline.Versioning;
using Installer.Msi.Abstractions.Installation;
using Installer.Msi.Abstractions.Manifest;
using Installer.Msi.Abstractions.Serialization;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;
using ModularPipelines.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the pipeline step that creates the SingleUser and MultiUser packages for each supported version of Revit.
/// </summary>
/// <param name="buildOptions">The options that locate the output directory.</param>
/// <param name="installerOptions">The options that contain the upgrade codes.</param>
[DependsOn<IncludeExecutablesModule>]
[DependsOn<PublishNativeExecutablesModule>]
[DependsOn<TestInstallersModule>]
public sealed class CreateInstallersModule(IOptions<BuildOptions> buildOptions, IOptions<InstallerOptions> installerOptions) : Module<InstallerPackage[]>
{
    private const string ManifestFileName = "installer.manifest.json";

    /// <inheritdoc />
    protected override async Task<InstallerPackage[]> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var addinsResult = await context.GetModule<IncludeExecutablesModule>();
        var executablesResult = await context.GetModule<PublishNativeExecutablesModule>();
        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var outputFolder = repository.Root.CreateFolder(buildOptions.Value.OutputDirectory);
        var packages = new List<InstallerPackage>();

        await using var wix = await WixInstallation.InstallAsync(context, cancellationToken);

        foreach (var publishedAddin in addinsResult.Value)
        {
            var addin = publishedAddin.Addin;
            var manifest = CreateManifest(addin, installerOptions.Value.UpgradeCodes[addin.Configuration], publishedAddin.Directory.Name, executablesResult.Value, outputFolder.Path);
            var manifestFile = publishedAddin.Directory.Parent!.GetFile(ManifestFileName);
            await manifestFile.WriteAsync(JsonSerializer.Serialize(manifest, InstallerJsonContext.Default.InstallerManifest), cancellationToken);

            await context.RunSubModuleAsync(addin.Configuration, token => BuildPackagesAsync(context, wix, manifestFile, token), cancellationToken);

            foreach (var installationMode in Enum.GetValues<InstallationMode>())
            {
                var package = outputFolder.GetFile(manifest.GetPackageFileName(installationMode));
                if (!package.Exists)
                {
                    throw new InvalidOperationException($"Cannot create the installer. The project 'Installer.Msi' did not write '{package.Name}' to '{outputFolder.Path}'. Check the output of the WiX Toolset.");
                }

                packages.Add(new InstallerPackage(addin, package));
                context.Summary.KeyValue("Artifacts", "Installer", package.Path);
            }
        }

        return [.. packages];
    }

    /// <summary>
    ///     Creates the installer manifest of the add-in for one version of Revit.
    /// </summary>
    /// <param name="addin">The version of the add-in.</param>
    /// <param name="upgradeCode">The upgrade code of the version of Revit.</param>
    /// <param name="contentPath">The path to the published add-in relative to the directory of the manifest.</param>
    /// <param name="executables">The output directories of the launcher and of the custom actions.</param>
    /// <param name="outputDirectory">The absolute path to the output directory of the packages.</param>
    private static InstallerManifest CreateManifest(AddinVersion addin, Guid upgradeCode, string contentPath, PublishNativeExecutablesResult executables, string outputDirectory)
    {
        return new InstallerManifest
        {
            RevitVersion = addin.RevitVersion,
            Version = addin.Version,
            UpgradeCode = upgradeCode,
            OutputDirectory = outputDirectory,
            CustomActionsLibrary = executables.CustomActionsLibrary.Path,
            Files =
            [
                new InstallerManifest.FileSet
                {
                    Role = FileSetRoles.Payload,
                    BasePath = contentPath,
                    Include = ["**"],
                    Exclude = ["**/*.addin", "**/*.pdb"]
                },
                new InstallerManifest.FileSet
                {
                    Role = FileSetRoles.Launcher,
                    BasePath = executables.Launcher.Path,
                    Include = ["revitlookup.exe"]
                },
                new InstallerManifest.FileSet
                {
                    Role = FileSetRoles.AddinManifest,
                    BasePath = contentPath,
                    Include = ["**/*.addin"]
                }
            ]
        };
    }

    /// <summary>
    ///     Runs the compiled installer project with the specified manifest.
    /// </summary>
    private static async Task BuildPackagesAsync(IModuleContext context, WixInstallation wix, FilePath manifestFile, CancellationToken cancellationToken)
    {
        var installerProject = new FilePath(Projects.Installer_Msi.FullName);
        var outputDirectory = installerProject.Folder!
            .GetFolder("bin")
            .GetFolder("Release");

        var builderFile = outputDirectory.FindFile(file => file.Name == $"{installerProject.NameWithoutExtension}.exe")
            ?? throw new InvalidOperationException($"Cannot create the installer. The directory '{outputDirectory.Path}' has no compiled project '{installerProject.NameWithoutExtension}'. Compile the solution in the Release configuration.");

        await context.Shell.RunAsync(
            builderFile.Path,
            [manifestFile.Path],
            new CommandExecutionOptions
            {
                WorkingDirectory = manifestFile.Folder!.Path,
                EnvironmentVariables = wix.EnvironmentVariables
            }, cancellationToken);
    }
}
