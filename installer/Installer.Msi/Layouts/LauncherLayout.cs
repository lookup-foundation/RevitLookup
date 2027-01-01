using System.Xml.Linq;
using RevitLookup.ServiceDefaults.Folders;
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

    private static readonly Guid SingleUserProgramCode = new("D68AE2C7-0823-4093-B0A8-BC4BCDD55C5F");
    private static readonly Guid MultiUserProgramCode = new("C8C638D8-48D9-4A18-BC1C-80D93C9C6BD1");
    private static readonly Guid SingleUserPathCode = new("FE4331CB-871E-477E-A3C6-189FA65350C6");
    private static readonly Guid MultiUserPathCode = new("B2975464-29C0-43E9-8DAC-B4EE9533A0A8");

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Assigns the shared identifier to the component of the launcher and adds the component of its entry in <c>PATH</c> to the feature of the command line.
        /// </summary>
        /// <param name="scope">The installation scope of the package.</param>
        /// <remarks>
        ///     Windows Installer removes a component together with the last version of Revit that installed it.
        ///     The method changes nothing in a package without the launcher.
        /// </remarks>
        public void AddSharedLauncher(InstallScope scope)
        {
            project.WixSourceGenerated += document => WriteLauncherToWixSource(document, scope);
        }
    }

    /// <summary>
    ///     Gets the directory of the launcher for the specified installation scope.
    /// </summary>
    /// <remarks>The window finds the launcher in the same folders and writes its path to the settings of the AI clients.</remarks>
    internal static string ResolveDirectory(InstallScope scope)
    {
        return scope is InstallScope.perUser
            ? $@"%LocalAppDataFolder%\Programs\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}"
            : $@"%ProgramFiles%\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}";
    }

    /// <summary>
    ///     Writes the shared identifier of the launcher and the component of its entry in <c>PATH</c> to the generated WiX source.
    /// </summary>
    /// <remarks>
    ///     WixSharp also creates a component for an environment variable, but its identifier differs between the versions of Revit.
    ///     The removal of one version would remove the entry that the other versions use.
    /// </remarks>
    private static void WriteLauncherToWixSource(XDocument document, InstallScope scope)
    {
        var program = document
            .FindAll("Component")
            .SingleOrDefault(static element => element.Parent?.Attribute("Id")?.Value == DirectoryId && element.Elements().Any(static child => child.Name.LocalName == "File"));

        if (program is null)
        {
            return;
        }

        program.SetAttributeValue("Guid", scope is InstallScope.perUser ? SingleUserProgramCode : MultiUserProgramCode);
        program.AddAfterSelf(new XElement(program.Name,
            new XAttribute("Id", PathVariableId),
            new XAttribute("Guid", scope is InstallScope.perUser ? SingleUserPathCode : MultiUserPathCode),
            new XAttribute("Bitness", program.Attribute("Bitness")!.Value),
            new XElement(program.Name.Namespace + "Environment",
                new XAttribute("Id", PathVariableId),
                new XAttribute("Name", "PATH"),
                new XAttribute("Value", $"[{DirectoryId}]"),
                new XAttribute("Action", "set"),
                new XAttribute("Part", "last"),
                new XAttribute("Permanent", "no"),
                new XAttribute("System", scope is InstallScope.perUser ? "no" : "yes"))));

        document
            .FindAll("Feature")
            .Single(static element => element.Attribute("Id")!.Value == FeatureLayout.CommandLineFeatureId)
            .Add(new XElement(program.Name.Namespace + "ComponentRef", new XAttribute("Id", PathVariableId)));
    }
}
