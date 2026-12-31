using System.Globalization;
using System.Xml.Linq;
using Installer.Msi.Abstractions.Manifest;
using RevitLookup.ServiceDefaults.Folders;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="Project" /> to register the installed version of RevitLookup for the launcher of the command line.
/// </summary>
public static class VersionLayout
{
    /// <summary>
    ///     The path of the registry key with one value for each installed version.
    /// </summary>
    private const string RegistryKey = $@"Software\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}\InstalledVersions";

    private const string ProgramFileName = "RevitLookup.Cli.exe";

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Adds the registry value from which the launcher reads the path of the command line.
        /// </summary>
        /// <param name="manifest">The manifest of the package.</param>
        /// <param name="scope">The installation scope of the package.</param>
        /// <remarks>The value is a part of the component with the command line. Windows Installer deletes it together with this version of RevitLookup.</remarks>
        public void RegisterVersion(InstallerManifest manifest, InstallScope scope)
        {
            project.WixSourceGenerated += document => WriteVersionToWixSource(document, manifest.RevitVersion, scope);
        }
    }

    /// <summary>
    ///     Writes the registry value to the component of the command line in the generated WiX source.
    /// </summary>
    /// <remarks>Windows Installer replaces the <see href="https://learn.microsoft.com/windows/win32/msi/formatted">reference to the file</see> with its full path.</remarks>
    private static void WriteVersionToWixSource(XDocument document, int revitVersion, InstallScope scope)
    {
        var program = document
            .FindAll("File")
            .Single(static element => Path.GetFileName(element.Attribute("Source")!.Value) == ProgramFileName);

        program.Parent!.Add(new XElement(program.Name.Namespace + "RegistryKey",
            new XAttribute("Root", scope is InstallScope.perUser ? "HKCU" : "HKLM"),
            new XAttribute("Key", RegistryKey),
            new XElement(program.Name.Namespace + "RegistryValue",
                new XAttribute("Name", revitVersion.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("Type", "string"),
                new XAttribute("Value", $"[#{program.Attribute("Id")!.Value}]"))));
    }
}
