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

using Installer.Msi.Abstractions.Installation;
using RevitLookup.Launcher.Versions;

namespace Installer.Msi.Tests.Packages;

[RequiresPackageTools]
[RequiresIsolatedRunner]
[NotInParallel(nameof(InstalledProducts))]
internal sealed class PackageInstallationTests
{
    private readonly PackageContent _content = new();

    [After(Test)]
    public void DeleteContent()
    {
        _content.Dispose();
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Uninstall_OneOfTwoVersions_PreservesOtherVersionAndLauncher(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package2026 = (await _content.CreatePackagesAsync("2026.1.4", cancellationToken))[mode];
        var package2027 = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken))[mode];
        var update2026 = (await _content.CreatePackagesAsync("2026.1.5", cancellationToken))[mode];
        var assembly2026 = products.GetAddinPath(2026, "RevitLookup", "RevitLookup.dll");
        var version2026 = new InstalledVersion("2026", products.GetAddinPath(2026, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));
        var version2027 = new InstalledVersion("2027", products.GetAddinPath(2027, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));

        // Act and Assert: two versions
        await products.InstallAsync(package2026, cancellationToken);
        await products.InstallAsync(package2027, cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That(File.Exists(assembly2026)).IsTrue();
            await Assert.That(File.Exists(products.GetAddinPath(2027, "RevitLookup.addin"))).IsTrue();
            await Assert.That(File.Exists(products.LauncherPath)).IsTrue();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(1);
            await Assert.That(InstalledVersions.Read()).IsEquivalentTo([version2026, version2027]);
        }

        // Act and Assert: the other version after the removal and its update
        await products.UninstallAsync(package2027, cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That(Directory.Exists(products.GetAddinPath(2027, "RevitLookup"))).IsFalse();
            await Assert.That(File.Exists(products.GetAddinPath(2027, "RevitLookup.addin"))).IsFalse();
            await Assert.That(File.Exists(assembly2026)).IsTrue();
            await Assert.That(File.Exists(products.LauncherPath)).IsTrue();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(1);
            await Assert.That(InstalledVersions.Read()).IsEquivalentTo([version2026]);
        }

        await products.InstallAsync(update2026, cancellationToken, replacedPackage: package2026);

        using (Assert.Multiple())
        {
            await Assert.That(await File.ReadAllTextAsync(assembly2026, cancellationToken)).IsEqualTo("2026.1.5");
            await Assert.That(File.Exists(products.LauncherPath)).IsTrue();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(1);
            await Assert.That(InstalledVersions.Read()).IsEquivalentTo([version2026]);
        }

        // Act and Assert: the last version
        await products.UninstallAsync(update2026, cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That(Directory.Exists(products.GetAddinPath(2026, "RevitLookup"))).IsFalse();
            await Assert.That(Directory.Exists(products.CompanyFolder)).IsFalse();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(0);
            await Assert.That(InstalledVersions.Read()).IsEmpty();
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Uninstall_OtherFileInCompanyFolder_DeletesOnlyLauncher(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken))[mode];
        var otherFile = Path.Combine(products.CompanyFolder, "other.txt");

        await products.InstallAsync(package, cancellationToken);
        await File.WriteAllTextAsync(otherFile, "other", cancellationToken);

        // Act
        await products.UninstallAsync(package, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(File.Exists(otherFile)).IsTrue();
            await Assert.That(Directory.Exists(Path.GetDirectoryName(products.LauncherPath))).IsFalse();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(0);
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Uninstall_VersionWithNewerLauncher_PreservesNewerLauncher(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var newerPackage = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken, launcher: TestPrograms.NewerFile))[mode];
        var olderPackage = (await _content.CreatePackagesAsync("2026.1.4", cancellationToken, launcher: TestPrograms.OlderFile))[mode];

        // Act
        await products.InstallAsync(newerPackage, cancellationToken);
        await products.InstallAsync(olderPackage, cancellationToken);
        await products.UninstallAsync(newerPackage, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(HasSameContent(products.LauncherPath, TestPrograms.NewerFile)).IsTrue();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(1);
        }

        await products.UninstallAsync(olderPackage, cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That(File.Exists(products.LauncherPath)).IsFalse();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(0);
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Install_UpdateWithOlderLibrary_InstallsLibraryOfUpdate(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken, library: TestPrograms.NewerFile))[mode];
        var update = (await _content.CreatePackagesAsync("2027.1.0", cancellationToken, library: TestPrograms.OlderFile))[mode];

        // Act
        await products.InstallAsync(package, cancellationToken);
        await products.InstallAsync(update, cancellationToken, replacedPackage: package);

        // Assert
        await Assert.That(HasSameContent(products.GetAddinPath(2027, "RevitLookup", "RevitLookup.Library.dll"), TestPrograms.OlderFile)).IsTrue();
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Install_UpdateWithoutCommandLine_PreservesSelectionAndEndsBackgroundProcess(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken))[mode];
        var update = (await _content.CreatePackagesAsync("2027.1.0", cancellationToken))[mode];
        var otherProgram = Path.Combine(_content.Root.FullName, "RevitLookup.Cli.exe");
        TestPrograms.Copy(otherProgram);

        await products.InstallAsync(package, cancellationToken, features: "RevitLookup");
        using var backgroundProcess = TestPrograms.Start(products.GetAddinPath(2027, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));
        using var otherProcess = TestPrograms.Start(otherProgram);

        // Act
        await products.InstallAsync(update, cancellationToken, replacedPackage: package);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(backgroundProcess.HasExited).IsTrue();
            await Assert.That(otherProcess.HasExited).IsFalse().Because("the process runs an executable of another folder");
            await Assert.That(await File.ReadAllTextAsync(products.GetAddinPath(2027, "RevitLookup", "RevitLookup.dll"), cancellationToken)).IsEqualTo("2027.1.0");
            await Assert.That(File.Exists(products.LauncherPath)).IsTrue();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(0);
        }

        otherProcess.Kill();
        await otherProcess.WaitForExitAsync(cancellationToken);
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Uninstall_OnlyVersionWithCommandLine_RemovesPathAndPreservesLauncher(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package2026 = (await _content.CreatePackagesAsync("2026.1.4", cancellationToken))[mode];
        var package2027 = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken))[mode];

        await products.InstallAsync(package2026, cancellationToken, features: "RevitLookup");
        await products.InstallAsync(package2027, cancellationToken);
        var pathEntries = products.LauncherPathEntries;

        // Act
        await products.UninstallAsync(package2027, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pathEntries).IsEqualTo(1);
            await Assert.That(File.Exists(products.LauncherPath)).IsTrue();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(0);
        }

        await products.UninstallAsync(package2026, cancellationToken);

        await Assert.That(Directory.Exists(products.CompanyFolder)).IsFalse();
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Install_UpdateWhileOtherVersionRunsLauncher_ReplacesLauncherAndPreservesProcesses(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package2026 = (await _content.CreatePackagesAsync("2026.1.4", cancellationToken, launcher: TestPrograms.NewerFile))[mode];
        var package2027 = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken, launcher: TestPrograms.NewerFile))[mode];
        var update2026 = (await _content.CreatePackagesAsync("2026.1.5", cancellationToken, launcher: TestPrograms.NewestFile))[mode];
        var version2026 = new InstalledVersion("2026", products.GetAddinPath(2026, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));
        var version2027 = new InstalledVersion("2027", products.GetAddinPath(2027, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));

        await products.InstallAsync(package2026, cancellationToken);
        await products.InstallAsync(package2027, cancellationToken);
        var launcher = products.StartProgram(products.LauncherPath);
        var command2027 = products.StartProgram(products.GetAddinPath(2027, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));

        // Act
        var exitCode = await products.InstallOverRunningProgramAsync(update2026, package2026, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exitCode).IsEqualTo(InstalledProducts.RestartRequired);
            await Assert.That(await File.ReadAllTextAsync(products.GetAddinPath(2026, "RevitLookup", "RevitLookup.dll"), cancellationToken)).IsEqualTo("2026.1.5");
            await Assert.That(HasSameContent(products.LauncherPath, TestPrograms.NewestFile)).IsTrue();
            await Assert.That(launcher.HasExited).IsFalse();
            await Assert.That(command2027.HasExited).IsFalse();
            await Assert.That(products.LauncherPathEntries).IsEqualTo(1);
            await Assert.That(InstalledVersions.Read()).IsEquivalentTo([version2026, version2027]);
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Install_UpdateWhileRevitUsesAddin_ChangesNothing(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var package = (await _content.CreatePackagesAsync("2027.0.4", cancellationToken))[mode];
        var update = (await _content.CreatePackagesAsync("2027.1.0", cancellationToken))[mode];
        var assembly = products.GetAddinPath(2027, "RevitLookup", "RevitLookup.dll");
        var revit = Path.Combine(_content.Root.FullName, "Revit.exe");
        TestPrograms.Copy(revit);

        await products.InstallAsync(package, cancellationToken);
        using var revitProcess = TestPrograms.Start(revit);

        // Act
        string log;
        await using (new FileStream(assembly, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            log = await products.FailInstallationAsync(update, cancellationToken);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(log).Contains("Revit 2027 is using RevitLookup. Close Revit 2027 and try again.");
            await Assert.That(await File.ReadAllTextAsync(assembly, cancellationToken)).IsEqualTo("2027.0.4");
        }

        revitProcess.Kill();
        await revitProcess.WaitForExitAsync(cancellationToken);
    }

    private static bool HasSameContent(string path, string expectedPath)
    {
        return File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(expectedPath));
    }
}
