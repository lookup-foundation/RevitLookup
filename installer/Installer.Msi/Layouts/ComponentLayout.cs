using System.Xml.Linq;
using RevitLookup.ServiceDefaults.Folders;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="Project" /> to separate the components of the installers of all versions of Revit and of their updates.
/// </summary>
public static class ComponentLayout
{
    private const string RegistryKey = $@"Software\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}\Components";

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Gives each component with a file or an environment variable its own registry value as the key path.
        /// </summary>
        /// <param name="scope">The installation scope of the package.</param>
        /// <remarks>
        ///     <para>
        ///         WixSharp writes one registry value for the components of all products in the folders of a user, and <see href="https://learn.microsoft.com/windows/win32/msi/organizing-applications-into-components">two components must not have the same key path</see>: the removal of one version of RevitLookup deletes the value of the others.
        ///     </para>
        ///     <para>
        ///         In the folders of the computer, the file is the key path by default. If an update contains a key file with a lower version, <see href="https://learn.microsoft.com/en-us/archive/blogs/astebner/why-windows-installer-removes-files-during-a-major-upgrade-if-they-go-backwards-in-version-numbers">Windows Installer skips the component and deletes the installed file</see>.
        ///     </para>
        /// </remarks>
        public void SeparateComponents(InstallScope scope)
        {
            project.WixSourceGenerated += document => WriteRegistryValuesToWixSource(document, scope);
        }
    }

    /// <summary>
    ///     Writes the registry value of each component to the generated WiX source, named after the identifier of the component.
    /// </summary>
    private static void WriteRegistryValuesToWixSource(XDocument document, InstallScope scope)
    {
        foreach (var component in document.FindAll("Component"))
        {
            var registryKeys = component.Elements().Where(static element => element.Name.LocalName == "RegistryKey").ToArray();
            if (registryKeys.Length == 0 && component.Elements().All(static element => element.Name.LocalName is not ("File" or "Environment")))
            {
                continue;
            }

            registryKeys.Remove();
            component.Add(new XElement(component.Name.Namespace + "RegistryKey",
                new XAttribute("Root", scope is InstallScope.perUser ? "HKCU" : "HKLM"),
                new XAttribute("Key", RegistryKey),
                new XElement(component.Name.Namespace + "RegistryValue",
                    new XAttribute("Name", component.Attribute("Guid")!.Value),
                    new XAttribute("Type", "string"),
                    new XAttribute("Value", "0"),
                    new XAttribute("KeyPath", "yes"))));
        }
    }
}
