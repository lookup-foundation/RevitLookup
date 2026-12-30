using Installer.Msi.Abstractions.Installation;
using Installer.Msi.Abstractions.Manifest;
using Installer.Msi.Abstractions.WindowsInstaller;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="InstallerManifest" /> to create the package of an installation mode.
/// </summary>
public static class PackageLayout
{
    /// <summary>
    ///     Defines extensions for <see cref="InstallerManifest" />.
    /// </summary>
    /// <param name="manifest">The manifest of the packages.</param>
    extension(InstallerManifest manifest)
    {
        /// <summary>
        ///     Creates the <see cref="Project" /> of the package for the specified installation mode.
        /// </summary>
        /// <param name="contentRoot">The root directory of the relative content paths.</param>
        /// <param name="mode">The installation mode of the package.</param>
        /// <returns>The project that builds the package.</returns>
        /// <exception cref="DirectoryNotFoundException">The base directory of a file set doesn't exist.</exception>
        /// <exception cref="InvalidDataException">A file set matches no files.</exception>
        /// <remarks>
        ///     <para>
        ///         A prerelease and its release have the same product version, therefore the package also replaces a product with the same version.
        ///     </para>
        ///     <para>
        ///         The package turns off the <see href="https://learn.microsoft.com/windows/win32/msi/using-windows-installer-with-restart-manager">Restart Manager</see>, which closes an open Revit in a quiet installation. The custom actions check the open Revit.
        ///     </para>
        ///     <para>
        ///         The package suppresses the <see href="https://learn.microsoft.com/windows/win32/msi/reboot">request to restart Windows</see>. An AI client can run the launcher during an update, and Windows only deletes the previous file of the launcher after a restart.
        ///     </para>
        /// </remarks>
        public Project CreatePackageLayout(DirectoryInfo contentRoot, InstallationMode mode)
        {
            var scope = mode switch
            {
                InstallationMode.SingleUser => InstallScope.perUser,
                InstallationMode.MultiUser => InstallScope.perMachine,
                _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
            };

            var mediaLayout = new MediaLayout(manifest);
            var project = new Project
            {
                OutDir = manifest.OutputDirectory,
                OutFileName = Path.GetFileNameWithoutExtension(manifest.GetPackageFileName(mode)),
                Name = manifest.DisplayName,
                GUID = manifest.UpgradeCode,
                UpgradeCode = manifest.UpgradeCode,
                ProductId = Guid.NewGuid(),
                Version = MsiVersion.Parse(manifest.Version),
                Platform = Platform.x64,
                Scope = scope,
                Dirs = manifest.CreateFeatureLayout(contentRoot, scope, mediaLayout),
                Media = mediaLayout.CreateMedia(),
                MajorUpgrade = new MajorUpgrade
                {
                    Schedule = UpgradeSchedule.afterInstallInitialize,
                    AllowSameVersionUpgrades = true,
                    DowngradeErrorMessage = MajorUpgrade.Default.DowngradeErrorMessage
                },
                Properties = [new Property("MSIRESTARTMANAGERCONTROL", "Disable"), new Property("REBOOT", "ReallySuppress")],
                ControlPanelInfo =
                {
                    Manufacturer = "Lookup Foundation",
                    HelpLink = "https://github.com/lookup-foundation/RevitLookup/issues",
                    ProductIcon = Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "ShellIcon.ico")
                }
            };

            // A wildcard adds every directory of the content, including one whose files the file set excludes.
            project.ResolveWildCards(pruneEmptyDirectories: true);

            project.ShareLauncher(scope);
            project.SeparateComponents(scope);
            project.RegisterVersion(manifest, scope);
            project.AddCustomActions(manifest.CustomActionsLibrary, manifest.AddinDirectoryId, scope);

            return project;
        }
    }
}
