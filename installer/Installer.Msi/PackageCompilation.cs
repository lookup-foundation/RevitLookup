using System.Diagnostics;
using WixSharp;

namespace Installer.Msi;

/// <summary>
///     Compiles the package of a <see cref="Project" /> with the WiX Toolset.
/// </summary>
public static class PackageCompilation
{
    /// <summary>
    ///     Defines extensions for <see cref="Project" />.
    /// </summary>
    /// <param name="project">The project of the package.</param>
    extension(Project project)
    {
        /// <summary>
        ///     Compiles the MSI package to the output directory of the project.
        /// </summary>
        /// <exception cref="InvalidOperationException">The WiX Toolset returned an error.</exception>
        /// <remarks>
        ///     <see cref="Project.BuildMsi" /> starts the same command, but WixSharp 2.15.1 can <see href="https://github.com/lookup-foundation/RevitLookup/issues/813">end the program</see> while it reads the error output of the tool.
        /// </remarks>
        public async Task CompileAsync()
        {
            var sourcePath = project.BuildWxs();
            var exitStatus = await Process.RunAsync("wix",
            [
                "build",
                .. Compiler.WixOptions.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                .. project.WixExtensions.SelectMany(static extension => new[] { "-ext", extension }),
                sourcePath,
                "-arch", project.Platform.ToString()!,
                "-o", Path.ChangeExtension(sourcePath, ".msi")
            ]);

            if (exitStatus.ExitCode != 0)
            {
                throw new InvalidOperationException($"Cannot create the installer. The WiX Toolset returned {exitStatus.ExitCode} for '{sourcePath}'. Check its output.");
            }

            System.IO.File.Delete(sourcePath);
            System.IO.File.Delete(Path.ChangeExtension(sourcePath, ".wixpdb"));
        }
    }
}
