// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Security.Cryptography;
using Installer.Updater;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Updates.Installation;
using static Installer.Updater.WindowsInstaller;

namespace Installer.Tests.Updater;

internal sealed class TestInstallation : ISignatureVerifier, IWindowsInstaller, IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
    private readonly List<string> _installedPackages = [];
    private readonly string _sha256;

    public TestInstallation()
    {
        byte[] content = [1, 2, 3];
        _sha256 = Convert.ToHexStringLower(SHA256.HashData(content));
        PackagePath = Path.Combine(_folder.FullName, "package.msi");
        File.WriteAllBytes(PackagePath, content);
    }

    public string RevitVersion { get; } = $"{Guid.NewGuid():N}";

    public string PackagePath { get; }

    public IReadOnlyList<string> InstalledPackages => _installedPackages;

    public Func<int> Install { get; set; } = static () => Success;

    public bool IsRevitOpen { get; set; }

    public bool IsSigned { get; set; } = true;

    public UpdateInstaller CreateInstaller()
    {
        // No process has the largest identifier, therefore the background process already ended
        var commandLine = new UpdaterCommandLine(int.MaxValue, RevitVersion, PackagePath, _sha256);

        return new UpdateInstaller(commandLine, this, this, () => IsRevitOpen, NullLogger.Instance);
    }

    public InstallationResult? TakeResult()
    {
        return new UpdateStore(_folder.FullName, NullLogger.Instance).TakeResult();
    }

    bool ISignatureVerifier.IsSignedByPublisher(string path)
    {
        return IsSigned;
    }

    int IWindowsInstaller.Install(string packagePath, string logPath)
    {
        _installedPackages.Add(packagePath);

        return Install();
    }

    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
