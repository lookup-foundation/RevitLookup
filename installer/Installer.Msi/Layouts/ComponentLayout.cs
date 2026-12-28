using System.Xml.Linq;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="Project" /> to separate the components of the installers of all versions of Revit.
/// </summary>
public static class ComponentLayout
{
    private const string RegistryKey = @"Software\Lookup Foundation\RevitLookup\Components";

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Gives each component in the folders of a user its own registry value.
        /// </summary>
        /// <remarks>
        ///     Windows Installer detects a component in the folders of a user by a registry value.
        ///     WixSharp writes one value for the components of all products, and <see href="https://learn.microsoft.com/windows/win32/msi/organizing-applications-into-components">two components must not have the same key path</see>: the removal of one version of RevitLookup deletes the value of the others.
        /// </remarks>
        public void SeparateComponents()
        {
            project.WixSourceGenerated += WriteRegistryValuesToWixSource;
        }
    }

    /// <summary>
    ///     Writes the registry value of each component to the generated WiX source, named after the identifier of the component.
    /// </summary>
    private static void WriteRegistryValuesToWixSource(XDocument document)
    {
        foreach (var registryKey in document.FindAll("RegistryKey"))
        {
            var component = registryKey.Parent!;
            registryKey.SetAttributeValue("Key", RegistryKey);
            registryKey.Elements().Single().SetAttributeValue("Name", component.Attribute("Guid")!.Value);
        }
    }
}
