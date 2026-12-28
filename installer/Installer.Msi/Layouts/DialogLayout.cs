using WixSharp;
using WixSharp.Controls;

namespace Installer.Msi.Layouts;

/// <summary>
///     Provides extension methods for <see cref="Project" /> to add the dialogs of the installer.
/// </summary>
public static class DialogLayout
{
    private static readonly string IconsDirectory = Path.Combine(AppContext.BaseDirectory, "Resources", "Icons");

    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Adds the welcome dialog, the tree of the features, and the images to the package.
        /// </summary>
        /// <remarks>The method requires Windows, because WixSharp creates the fonts of the dialogs with GDI+.</remarks>
        public void AddDialogs()
        {
            project.UI = WUI.WixUI_FeatureTree;
            project.BannerImage = Path.Combine(IconsDirectory, "BannerImage.png");
            project.BackgroundImage = Path.Combine(IconsDirectory, "BackgroundImage.png");
            project.CustomUI = new DialogSequence()
                .On(NativeDialogs.WelcomeDlg, Buttons.Next, new ShowDialog(NativeDialogs.CustomizeDlg, Condition.NOT_Installed))
                .On(NativeDialogs.CustomizeDlg, Buttons.Back, new ShowDialog(NativeDialogs.WelcomeDlg, Condition.NOT_Installed));
        }
    }
}
