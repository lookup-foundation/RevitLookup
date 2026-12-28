using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Updates.Installation;

namespace Installer.Updater.Tests;

/// <summary>
///     Represents a downloaded package together with Windows Installer and the open Revit of the test.
/// </summary>
internal sealed class TestInstallation : ISignatureVerifier, IWindowsInstaller, IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
    private readonly List<string> _installedPackages = [];
    private readonly string _sha256;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TestInstallation" /> class.
    /// </summary>
    public TestInstallation()
    {
        byte[] content = [1, 2, 3];
        _sha256 = Convert.ToHexStringLower(SHA256.HashData(content));
        PackagePath = Path.Combine(_folder.FullName, "package.msi");
        File.WriteAllBytes(PackagePath, content);
    }

    /// <summary>
    ///     Gets the version, which no other test uses.
    /// </summary>
    public string RevitVersion { get; } = $"{Guid.NewGuid():N}";

    /// <summary>
    ///     Gets the path of the downloaded package.
    /// </summary>
    public string PackagePath { get; }

    /// <summary>
    ///     Gets the packages that Windows Installer received.
    /// </summary>
    public IReadOnlyList<string> InstalledPackages => _installedPackages;

    /// <summary>
    ///     Gets or sets the function that installs a package and returns the exit code.
    /// </summary>
    public Func<int> Install { get; set; } = static () => WindowsInstaller.Success;

    /// <summary>
    ///     Gets or sets a value indicating whether a Revit of the same version is open.
    /// </summary>
    public bool IsRevitOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the publisher of RevitLookup signed the package.
    /// </summary>
    public bool IsSigned { get; set; } = true;

    /// <summary>
    ///     Creates the updater for the downloaded package.
    /// </summary>
    /// <returns>The updater.</returns>
    public UpdateInstaller CreateInstaller()
    {
        // No process has the largest identifier, therefore the background process already ended
        var commandLine = new UpdaterCommandLine(int.MaxValue, RevitVersion, PackagePath, _sha256);

        return new UpdateInstaller(commandLine, this, this, () => IsRevitOpen, NullLogger.Instance);
    }

    /// <summary>
    ///     Reads the result that the next background process receives.
    /// </summary>
    /// <returns>The result, or <see langword="null" /> if the updater wrote none.</returns>
    public InstallationResult? TakeResult()
    {
        return new UpdateStore(_folder.FullName, NullLogger.Instance).TakeResult();
    }

    /// <inheritdoc />
    bool ISignatureVerifier.IsSignedByPublisher(string path)
    {
        return IsSigned;
    }

    /// <inheritdoc />
    int IWindowsInstaller.Install(string packagePath, string logPath)
    {
        _installedPackages.Add(packagePath);

        return Install();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
