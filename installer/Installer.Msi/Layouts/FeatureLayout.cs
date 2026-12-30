using System.Globalization;
using Installer.Msi.Abstractions.Manifest;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="InstallerManifest" /> to create the directories and the features of the package.
/// </summary>
public static class FeatureLayout
{
    /// <summary>
    ///     The identifier of the feature that installs the add-in, the window, and the launcher of the command line.
    /// </summary>
    /// <remarks>An update preserves the selection of a feature with the same identifier.</remarks>
    public const string AddinFeatureId = "RevitLookup";

    /// <summary>
    ///     The identifier of the feature that adds the launcher of the command line to <c>PATH</c>.
    /// </summary>
    /// <remarks>An update preserves the selection of a feature with the same identifier.</remarks>
    public const string CommandLineFeatureId = "CommandLine";

    /// <summary>
    ///     The first version of Revit that reads the add-in manifests of all users from Program Files in place of ProgramData.
    /// </summary>
    private const int ProgramFilesAddinsRevitVersion = 2027;

    /// <summary>
    ///     Defines extensions for <see cref="InstallerManifest" />.
    /// </summary>
    /// <param name="manifest">The manifest of the package.</param>
    extension(InstallerManifest manifest)
    {
        /// <summary>
        ///     Creates the <see cref="Dir" /> trees that install the files of the manifest to the add-ins directory of Revit and to the directory of the launcher.
        /// </summary>
        /// <param name="contentRoot">The root directory of the relative content paths.</param>
        /// <param name="scope">The installation scope of the package.</param>
        /// <param name="mediaLayout">The cabinet layout of the package.</param>
        /// <returns>The add-ins directory, and the directory of the launcher if the manifest contains one.</returns>
        /// <exception cref="DirectoryNotFoundException">The base directory of a file set doesn't exist.</exception>
        /// <exception cref="InvalidDataException">A file set matches no files.</exception>
        /// <remarks>
        ///     A person cannot turn off the add-in and the launcher, because an AI client starts the MCP server with the launcher.
        ///     The feature of the command line is a child of the add-in, and Windows Installer installs a child only with its parent.
        /// </remarks>
        public Dir[] CreateFeatureLayout(DirectoryInfo contentRoot, InstallScope scope, MediaLayout mediaLayout)
        {
            var addinFeature = new Feature
            {
                Id = AddinFeatureId,
                Name = manifest.DisplayName,
                Description = "Installs the add-in and its window",
                Display = FeatureDisplay.expand,
                AllowChange = false
            };

            var addinFiles = manifest.Files
                .Where(static fileSet => fileSet.Role != FileSetRoles.Launcher)
                .Select(fileSet => CreateFiles(fileSet, addinFeature, contentRoot, mediaLayout))
                .Cast<WixEntity>()
                .ToArray();

            var versionDirectory = new Dir(new Id(manifest.AddinDirectoryId), manifest.RevitVersion.ToString(CultureInfo.InvariantCulture), addinFiles);
            var addinsDirectory = new InstallDir(ResolveAddinsRoot(manifest.RevitVersion, scope), versionDirectory);

            var launcherFiles = manifest.Files.SingleOrDefault(static fileSet => fileSet.Role == FileSetRoles.Launcher);
            if (launcherFiles is null)
            {
                return [addinsDirectory];
            }

            var commandLineFeature = new Feature
            {
                Id = CommandLineFeatureId,
                Name = "Command line",
                Description = "Adds the revitlookup command to PATH"
            };

            addinFeature.Add(commandLineFeature);

            return
            [
                addinsDirectory,
                new Dir(new Id(LauncherLayout.DirectoryId), LauncherLayout.ResolveDirectory(scope), CreateFiles(launcherFiles, addinFeature, contentRoot, mediaLayout))
            ];
        }

        /// <summary>
        ///     Gets the identifier of the directory that contains <c>RevitLookup.addin</c>.
        /// </summary>
        /// <remarks>A formatted value of Windows Installer references the directory as <c>[INSTALL2027]</c>.</remarks>
        public string AddinDirectoryId => $"INSTALL{manifest.RevitVersion.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    ///     Selects the files of a single file set and assigns them to the specified feature and cabinet.
    /// </summary>
    private static Files CreateFiles(InstallerManifest.FileSet fileSet, Feature feature, DirectoryInfo contentRoot, MediaLayout mediaLayout)
    {
        var basePath = Path.GetFullPath(Path.Combine(contentRoot.FullName, fileSet.BasePath));
        if (!Directory.Exists(basePath))
        {
            throw new DirectoryNotFoundException($"Cannot create the installer. The base directory '{basePath}' of the '{fileSet.Role}' file set does not exist.");
        }

        var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);
        matcher.AddIncludePatterns(fileSet.Include);
        matcher.AddExcludePatterns(fileSet.Exclude);

        var matchingResult = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(basePath)));
        if (!matchingResult.HasMatches)
        {
            throw new InvalidDataException($"Cannot create the installer. The '{fileSet.Role}' file set selects no files in '{basePath}'. Check the include and exclude patterns of the file set.");
        }

        var selectedFiles = matchingResult.Files
            .Select(match => Path.GetFullPath(Path.Combine(basePath, match.Path)))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        LogSelectedFiles(fileSet, selectedFiles);

        var diskId = mediaLayout.ResolveDiskId(fileSet.Role);
        var selectedPaths = selectedFiles.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return new Files(feature, Path.Combine(basePath, "*.*"), path => selectedPaths.Contains(Path.GetFullPath(path)))
        {
            OnProcess = file => file.AttributesDefinition = $"DiskId={diskId}"
        };
    }

    /// <summary>
    ///     Gets the Revit add-ins directory for the specified version of Revit and installation scope.
    /// </summary>
    private static string ResolveAddinsRoot(int revitVersion, InstallScope scope)
    {
        if (scope is InstallScope.perUser)
        {
            return @"%AppDataFolder%\Autodesk\Revit\Addins";
        }

        return revitVersion switch
        {
            >= ProgramFilesAddinsRevitVersion => @"%ProgramFiles%\Autodesk\Revit\Addins",
            _ => @"%CommonAppDataFolder%\Autodesk\Revit\Addins"
        };
    }

    /// <summary>
    ///     Writes the selected files of a file set to the console.
    /// </summary>
    private static void LogSelectedFiles(InstallerManifest.FileSet fileSet, string[] selectedFiles)
    {
        Console.WriteLine($"{fileSet.Role} files ({selectedFiles.Length}):");

        foreach (var selectedFile in selectedFiles)
        {
            Console.WriteLine($"- {selectedFile}");
        }
    }
}
