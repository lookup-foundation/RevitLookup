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

using Installer.Updater;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;
using TUnit.Core.Enums;
using static Installer.Updater.WindowsInstaller;

namespace Installer.Tests.Updater;

internal sealed class UpdateInstallerTests
{
    [Test]
    [Arguments(0, false, false)]
    [Arguments(1602, true, false)]
    [Arguments(1603, false, false)]
    [Arguments(1618, false, true)]
    [Arguments(1925, true, false)]
    [Arguments(3010, false, true)]
    public async Task Run_VerifiedPackage_WritesExitCode(int exitCode, bool isDeclined, bool isPostponed)
    {
        // Arrange
        using var installation = new TestInstallation();
        installation.Install = () => exitCode;

        // Act
        var updaterExitCode = installation.CreateInstaller().Run();

        // Assert
        await Assert.That(updaterExitCode).IsEqualTo(exitCode);
        await Assert.That(installation.InstalledPackages).IsEquivalentTo([installation.PackagePath]);
        await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult { ExitCode = exitCode, IsDeclined = isDeclined, IsPostponed = isPostponed });
    }

    [Test]
    public async Task Run_OpenRevit_PostponesInstallation()
    {
        // Arrange
        using var installation = new TestInstallation();
        installation.IsRevitOpen = true;

        // Act
        installation.CreateInstaller().Run();

        // Assert
        await Assert.That(installation.InstalledPackages).IsEmpty();
        await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult { IsPostponed = true });
    }

    [Test]
    [Arguments(1602, true, false)]
    [Arguments(1603, false, true)]
    public async Task Run_RevitOpenedDuringQuestion_PostponesOnlyFailedInstallation(int exitCode, bool isDeclined, bool isPostponed)
    {
        // Arrange
        using var installation = new TestInstallation();
        installation.Install = () =>
        {
            installation.IsRevitOpen = true;

            return exitCode;
        };

        // Act
        installation.CreateInstaller().Run();

        // Assert
        await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult { ExitCode = exitCode, IsDeclined = isDeclined, IsPostponed = isPostponed });
    }

    [Test]
    public async Task Run_ChangedPackage_InstallsNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var installation = new TestInstallation();
        await File.WriteAllTextAsync(installation.PackagePath, "Changed", cancellationToken);

        // Act
        installation.CreateInstaller().Run();

        // Assert
        await Assert.That(installation.InstalledPackages).IsEmpty();
        await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult());
    }

    [Test]
    public async Task Run_OtherPublisher_InstallsNothing()
    {
        // Arrange
        using var installation = new TestInstallation();
        installation.IsSigned = false;

        // Act
        installation.CreateInstaller().Run();

        // Assert
        await Assert.That(installation.InstalledPackages).IsEmpty();
        await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult());
    }

    [Test]
    public async Task Run_RejectedWindowsInstaller_WritesFailure()
    {
        // Arrange
        using var installation = new TestInstallation();
        installation.Install = static () => throw new UnauthorizedAccessException();

        // Act
        var exitCode = installation.CreateInstaller().Run();

        // Assert
        await Assert.That(exitCode).IsEqualTo(UpdateInstaller.Failure);
        await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult());
    }

    [Test]
    public async Task Run_DuringInstallation_BlocksOtherUpdaters()
    {
        // Arrange
        using var installation = new TestInstallation();
        var isInstallationRunning = false;
        var secondExitCode = 0;
        installation.Install = () =>
        {
            isInstallationRunning = UpdateInstallation.IsRunning(installation.RevitVersion);

            // The mutex belongs to a thread, therefore the second updater runs on another one
            var secondUpdater = new Thread(() => secondExitCode = installation.CreateInstaller().Run());
            secondUpdater.Start();
            secondUpdater.Join();

            return Success;
        };

        // Act
        installation.CreateInstaller().Run();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isInstallationRunning).IsTrue();
            await Assert.That(secondExitCode).IsEqualTo(UpdateInstaller.Failure);
            await Assert.That(installation.InstalledPackages).HasSingleItem();
        }
    }

    [Test]
    [RunOn(OS.Windows)]
    public async Task Run_DuringInstallation_BlocksChangesOfPackage()
    {
        // Arrange
        using var installation = new TestInstallation();
        Exception? failure = null;
        installation.Install = () =>
        {
            try
            {
                File.WriteAllText(installation.PackagePath, "Changed");
            }
            catch (IOException exception)
            {
                failure = exception;
            }

            return Success;
        };

        // Act
        installation.CreateInstaller().Run();

        // Assert
        await Assert.That(failure).IsNotNull();
    }
}
