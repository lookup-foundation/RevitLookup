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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Signatures;
using Host = Installer.Updater.Host;

namespace Installer.Tests.Updater;

internal sealed class TestInstallation : ISignatureVerifier, IWindowsInstaller, IDisposable
{
    /// <summary>
    ///     The exit code of a complete installation.
    /// </summary>
    public const int Success = 0;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
    private readonly List<string> _installedPackages = [];

    public TestInstallation()
    {
        byte[] content = [1, 2, 3];
        PackagePath = Path.Combine(_folder.FullName, "package.msi");
        CommandLine = new UpdaterCommandLine(int.MaxValue, RevitVersion, PackagePath, Convert.ToHexStringLower(SHA256.HashData(content)));
        Folders = new ProductFolderOptions { RoamingDataPath = _folder.FullName, LocalDataPath = _folder.FullName };
        File.WriteAllBytes(PackagePath, content);
    }

    public string RevitVersion { get; } = $"{Guid.NewGuid():N}";

    public string PackagePath { get; }

    public UpdaterCommandLine CommandLine { get; }

    public ProductFolderOptions Folders { get; }

    public IReadOnlyList<string> InstalledPackages => _installedPackages;

    public Func<int> Install { get; set; } = static () => Success;

    public bool IsRevitOpen { get; set; }

    public bool IsSigned { get; set; } = true;

    public UpdateInstaller CreateInstaller()
    {
        var processes = new RevitProcesses(RevitVersion, () => IsRevitOpen ? [Environment.ProcessId] : []);

        return new UpdateInstaller(CommandLine, new UpdateStore(_folder.FullName, NullLogger.Instance), this, this, processes, NullLogger<UpdateInstaller>.Instance);
    }

    public IHost CreateHost()
    {
        var builder = Host.CreateBuilder(CommandLine, BuildEnvironment.Name);
        builder.Services.AddSingleton(Options.Create(Folders));
        builder.Services.Replace(ServiceDescriptor.Singleton<ISignatureVerifier>(this));
        builder.Services.Replace(ServiceDescriptor.Singleton<IWindowsInstaller>(this));

        return builder.Build();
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
