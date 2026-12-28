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

using System.ComponentModel;
using System.Diagnostics;
using RevitLookup.Cli.Updates;
using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Cli.Tests.Updates;

internal sealed class UpdaterLauncherTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
    private readonly string _packagePath;
    private readonly List<ProcessStartInfo> _startedProcesses = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="UpdaterLauncherTests" /> class.
    /// </summary>
    public UpdaterLauncherTests()
    {
        _packagePath = Path.Combine(_folder.FullName, "package with spaces.msi");
        File.WriteAllText(Path.Combine(_folder.CreateSubdirectory("Installed").FullName, UpdaterCommandLine.ExecutableName), "Version 2");
        File.WriteAllText(Path.Combine(_folder.CreateSubdirectory("Copy").FullName, UpdaterCommandLine.ExecutableName), "Version 1");
    }

    [Test]
    [Arguments(InstallationKind.SingleUser, "")]
    [Arguments(InstallationKind.MultiUser, "runas")]
    public async Task Start_InstalledUpdater_StartsCopyWithRightsOfInstallation(InstallationKind kind, string verb, CancellationToken cancellationToken)
    {
        // Arrange
        var launcher = CreateLauncher(kind, startInfo =>
        {
            _startedProcesses.Add(startInfo);

            return null;
        });

        // Act
        launcher.Start(_packagePath, "4604d46d");

        // Assert
        var startInfo = _startedProcesses[0];
        var isParsed = UpdaterCommandLine.TryParse(startInfo.ArgumentList, out var commandLine);
        using (Assert.Multiple())
        {
            await Assert.That(startInfo.FileName).IsEqualTo(Path.Combine(_folder.FullName, "Copy", UpdaterCommandLine.ExecutableName));
            await Assert.That(startInfo.Verb).IsEqualTo(verb);
            await Assert.That(startInfo.UseShellExecute).IsTrue();
            await Assert.That(isParsed).IsTrue();
            await Assert.That(commandLine).IsEqualTo(new UpdaterCommandLine(Environment.ProcessId, "2027", _packagePath, "4604d46d"));
            await Assert.That(await File.ReadAllTextAsync(startInfo.FileName, cancellationToken)).IsEqualTo("Version 2");
        }
    }

    [Test]
    public async Task Start_DeclinedAdministratorRights_ThrowsOperationCanceled()
    {
        // Arrange
        var launcher = CreateLauncher(InstallationKind.MultiUser, static _ => throw new Win32Exception(1223));

        // Assert
        await Assert.That(() => launcher.Start(_packagePath, "4604d46d")).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Start_RejectedProcess_ThrowsWin32Exception()
    {
        // Arrange
        var launcher = CreateLauncher(InstallationKind.SingleUser, static _ => throw new Win32Exception(5));

        // Assert
        await Assert.That(() => launcher.Start(_packagePath, "4604d46d")).Throws<Win32Exception>();
    }

    [Test]
    public async Task Start_MissingUpdater_ThrowsIOException()
    {
        // Arrange
        Directory.Delete(Path.Combine(_folder.FullName, "Installed"), recursive: true);

        // Assert
        await Assert.That(() => CreateLauncher(InstallationKind.SingleUser, static _ => null).Start(_packagePath, "4604d46d")).Throws<IOException>();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }

    private UpdaterLauncher CreateLauncher(InstallationKind kind, Func<ProcessStartInfo, Process?> startProcess)
    {
        return new UpdaterLauncher("2027", kind, Path.Combine(_folder.FullName, "Installed"), Path.Combine(_folder.FullName, "Copy"), startProcess);
    }
}
