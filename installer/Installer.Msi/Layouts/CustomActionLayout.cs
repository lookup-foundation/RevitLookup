using System.Xml.Linq;
using Installer.Msi.Abstractions.WindowsInstaller;
using WixSharp;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="Project" /> to schedule the custom actions that release the files of the installed add-in.
/// </summary>
/// <remarks>
///     <para>
///         Before <c>InstallValidate</c>, an immediate action stops the installation if a Revit uses the add-in.
///         After <c>InstallInitialize</c>, a deferred action repeats the check and ends the processes of the add-in. <c>InstallExecute</c> runs it before <c>RemoveExistingProducts</c> deletes the files of the installed version.
///         A major upgrade doesn't run the actions of the version that it replaces.
///     </para>
///     <para>
///         The package for the current user runs the actions as this user. The package for all users runs the deferred action as LocalSystem.
///     </para>
/// </remarks>
public static class CustomActionLayout
{
    private const string BinaryId = "CustomActionsLibrary";

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Adds the custom actions to the package.
        /// </summary>
        /// <param name="customActionsLibrary">The path to the library of the custom actions.</param>
        /// <param name="addinDirectoryId">The identifier of the directory that contains <c>RevitLookup.addin</c>.</param>
        /// <param name="scope">The installation scope of the package.</param>
        public void AddCustomActions(string customActionsLibrary, string addinDirectoryId, InstallScope scope)
        {
            project.Binaries = [new Binary(new Id(BinaryId), customActionsLibrary)];
            project.Actions =
            [
                .. CreateActions(CustomActionNames.CheckRunningRevit, Execute.immediate, Step.InstallValidate, addinDirectoryId, impersonate: true),
                .. CreateActions(CustomActionNames.EndRunningApplications, Execute.deferred, Step.InstallExecute, addinDirectoryId, impersonate: scope is InstallScope.perUser)
            ];

            project.WixSourceGenerated += WriteCustomActionsToWixSource;
        }
    }

    /// <summary>
    ///     Creates a custom action of the library, and the action that sets the property with the directory of the add-in.
    /// </summary>
    private static WixSharp.Action[] CreateActions(string name, Execute execute, Step nextStep, string addinDirectoryId, bool impersonate)
    {
        var condition = new Condition("NOT UPGRADINGPRODUCTCODE");
        var directoryAction = new SetPropertyAction(new Id($"Set{name}"), name, $"[{addinDirectoryId}]")
        {
            Execute = Execute.immediate,
            Return = Return.check,
            When = When.Before,
            Step = new Step(name),
            Condition = condition
        };

        var customAction = new BinaryFileAction(new Id(name), BinaryId, name)
        {
            Execute = execute,
            Impersonate = impersonate,
            Return = Return.check,
            When = When.Before,
            Step = nextStep,
            Condition = condition
        };

        return [directoryAction, customAction];
    }

    /// <summary>
    ///     Writes the entry point of each custom action and the place of <c>InstallExecute</c> to the generated WiX source.
    /// </summary>
    /// <remarks>WixSharp writes the command line of an executable for a <see cref="BinaryFileAction" />. A library requires the name of the entry point.</remarks>
    private static void WriteCustomActionsToWixSource(XDocument document)
    {
        foreach (var customAction in document.FindAll("CustomAction").Where(static element => element.Attribute("BinaryRef")?.Value == BinaryId))
        {
            customAction.SetAttributeValue("ExeCommand", null);
            customAction.SetAttributeValue("DllEntry", customAction.Attribute("Id")!.Value);
        }

        var sequence = document.FindAll("InstallExecuteSequence").Single();
        sequence.Add(new XElement(sequence.Name.Namespace + "InstallExecute", new XAttribute("Before", "RemoveExistingProducts")));
    }
}
