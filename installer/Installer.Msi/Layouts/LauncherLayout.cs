using System.Xml.Linq;
using RevitLookup.Contracts.Folders;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="Project" /> to share the launcher of the command line between the installers of all versions of Revit.
/// </summary>
/// <remarks>
///     The launcher and its entry in <c>PATH</c> are one component with the same identifier in every installer.
///     Windows Installer counts the products that installed the component and deletes it with the last one.
///     A <see href="https://learn.microsoft.com/windows/win32/msi/changing-the-component-code">component with another target folder</see> requires another identifier, therefore each installation scope has its own.
/// </remarks>
public static class LauncherLayout
{
    /// <summary>
    ///     The identifier of the directory that contains the launcher.
    /// </summary>
    public const string DirectoryId = "LAUNCHERFOLDER";

    private const string PathVariableId = "LauncherPath";

    private static readonly Guid SingleUserComponentCode = new("D68AE2C7-0823-4093-B0A8-BC4BCDD55C5F");
    private static readonly Guid MultiUserComponentCode = new("C8C638D8-48D9-4A18-BC1C-80D93C9C6BD1");

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Assigns the shared identifier to the component of the launcher and adds the directory of the launcher to <c>PATH</c>.
        /// </summary>
        /// <param name="scope">The installation scope of the package.</param>
        /// <remarks>The method changes nothing in a package without the launcher.</remarks>
        public void ShareLauncher(InstallScope scope)
        {
            project.WixSourceGenerated += document => WriteLauncherToWixSource(document, scope);
        }
    }

    /// <summary>
    ///     Gets the directory of the launcher for the specified installation scope.
    /// </summary>
    internal static string ResolveDirectory(InstallScope scope)
    {
        return scope is InstallScope.perUser
            ? $@"%LocalAppDataFolder%\Programs\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}"
            : $@"%ProgramFiles%\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}";
    }

    /// <summary>
    ///     Writes the shared identifier and the entry in <c>PATH</c> to the component of the launcher in the generated WiX source.
    /// </summary>
    /// <remarks>
    ///     WixSharp creates a separate component for an environment variable, and its identifier differs between the versions of Revit.
    ///     The removal of one version would remove the entry that the other versions use.
    /// </remarks>
    private static void WriteLauncherToWixSource(XDocument document, InstallScope scope)
    {
        var component = document
            .FindAll("Component")
            .SingleOrDefault(static element => element.Parent?.Attribute("Id")?.Value == DirectoryId && element.Elements().Any(static child => child.Name.LocalName == "File"));

        if (component is null)
        {
            return;
        }

        component.SetAttributeValue("Guid", scope is InstallScope.perUser ? SingleUserComponentCode : MultiUserComponentCode);
        component.Add(new XElement(component.Name.Namespace + "Environment",
            new XAttribute("Id", PathVariableId),
            new XAttribute("Name", "PATH"),
            new XAttribute("Value", $"[{DirectoryId}]"),
            new XAttribute("Action", "set"),
            new XAttribute("Part", "last"),
            new XAttribute("Permanent", "no"),
            new XAttribute("System", scope is InstallScope.perUser ? "no" : "yes")));
    }
}
