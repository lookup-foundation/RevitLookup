using System.Globalization;
using Autodesk.PackageBuilder;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the pipeline step that creates the Autodesk bundle with the add-in for each supported version of Revit.
/// </summary>
/// <param name="buildOptions">The options that locate the output directory.</param>
/// <param name="bundleOptions">The vendor details of the bundle.</param>
[DependsOn<ResolveVersioningModule>]
[DependsOn<IncludeExecutablesModule>]
public sealed class CreateBundleModule(IOptions<BuildOptions> buildOptions, IOptions<BundleOptions> bundleOptions) : Module<FilePath>
{
    private const string ApplicationName = "RevitLookup";

    /// <inheritdoc />
    protected override async Task<FilePath> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var addinsResult = await context.GetModule<IncludeExecutablesModule>();
        var addins = addinsResult.Value;

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var outputFile = repository.Root
            .CreateFolder(buildOptions.Value.OutputDirectory)
            .GetFile($"{ApplicationName}.bundle.zip");

        var bundleFolder = FolderPath.CreateTemporaryFolder();
        try
        {
            foreach (var publishedAddin in addins)
            {
                var contentFolder = bundleFolder.CreateFolder(GetContentPath(publishedAddin.Addin));
                await publishedAddin.Directory.CopyToAsync(contentFolder.Path, cancellationToken);
            }

            WriteManifest(bundleFolder.GetFile("PackageContents.xml").Path, versioningResult.Value.Version, addins.Select(publishedAddin => publishedAddin.Addin), bundleOptions.Value);

            if (outputFile.Exists)
            {
                await outputFile.DeleteAsync(cancellationToken);
            }

            await context.Files.Zip.CreateFromDirectoryAsync(bundleFolder, outputFile.Path, cancellationToken: cancellationToken);
        }
        finally
        {
            bundleFolder.Delete();
        }

        context.Summary.KeyValue("Artifacts", "Bundle", outputFile.Path);

        return outputFile;
    }

    /// <summary>
    ///     Writes the manifest of the bundle.
    /// </summary>
    /// <param name="path">The path to the <c>PackageContents.xml</c> file.</param>
    /// <param name="version">The version of the release.</param>
    /// <param name="addins">The versions of the add-in that the bundle contains.</param>
    /// <param name="vendor">The vendor details.</param>
    internal static void WriteManifest(string path, string version, IEnumerable<AddinVersion> addins, BundleOptions vendor)
    {
        BuilderUtils.Build<PackageContentsBuilder>(builder =>
        {
            builder.ApplicationPackage.Create()
                .ProductType(ProductTypes.Application)
                .AutodeskProduct(AutodeskProducts.Revit)
                .Name(ApplicationName)
                .AppVersion(version);

            builder.CompanyDetails.Create(vendor.VendorName)
                .Email(vendor.VendorEmail)
                .Url(vendor.VendorUrl);

            foreach (var addin in addins)
            {
                builder.Components.CreateEntry($"Revit {addin.RevitVersion.ToString(CultureInfo.InvariantCulture)}")
                    .RevitPlatform(addin.RevitVersion)
                    .AppName(ApplicationName)
                    .ModuleName($"./{GetContentPath(addin)}/{ApplicationName}.addin");
            }
        }, path);
    }

    /// <summary>
    ///     Gets the path to the files for one version of Revit relative to the root of the bundle.
    /// </summary>
    private static string GetContentPath(AddinVersion addin)
    {
        return $"Contents/{addin.RevitVersion.ToString(CultureInfo.InvariantCulture)}";
    }
}
