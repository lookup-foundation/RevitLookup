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

namespace Installer.Msi.Tests.Packages;

[RequiresPackageTools]
[RequiresIsolatedRunner]
[NotInParallel(nameof(InstalledProducts))]
internal sealed class ReleasedPackageTests
{
    private static readonly Guid UpgradeCode2026 = new("468ECD03-68D6-4D99-B04C-13D72AB47CBC");
    private static readonly Guid UpgradeCode2027 = new("8CCB4872-7F50-43C9-B3FE-50FEF55F96F4");

    private readonly PackageContent _content = new();

    [After(Test)]
    public void DeleteContent()
    {
        _content.Dispose();
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Install_UpdateOfTwoReleasedVersions_ReplacesAllFiles(InstallationMode mode, CancellationToken cancellationToken)
    {
        // Arrange
        await using var products = InstalledProducts.Create(mode);
        var released2026 = await DownloadAsync($"RevitLookup-2026.1.4-{mode}.msi", cancellationToken);
        var released2027 = await DownloadAsync($"RevitLookup-2027.0.4-{mode}.msi", cancellationToken);
        var update2026 = (await _content.CreatePackagesAsync("2026.2.0", cancellationToken, upgradeCode: UpgradeCode2026))[mode];
        var update2027 = (await _content.CreatePackagesAsync("2027.1.0", cancellationToken, upgradeCode: UpgradeCode2027))[mode];

        await products.InstallAsync(released2026, cancellationToken);
        await products.InstallAsync(released2027, cancellationToken);

        // Act
        await products.InstallAsync(update2027, cancellationToken, replacedPackage: released2027);
        await products.InstallAsync(update2026, cancellationToken, replacedPackage: released2026);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetInstalledFiles(products, 2027)).IsEquivalentTo(["RevitLookup.dll", "RevitLookup.Desktop.exe", "RevitLookup.Cli.exe"]);
            await Assert.That(GetInstalledFiles(products, 2026)).IsEquivalentTo(["RevitLookup.dll", "RevitLookup.Desktop.exe", "RevitLookup.Cli.exe"]);
            await Assert.That(await File.ReadAllTextAsync(products.GetAddinPath(2026, "RevitLookup.addin"), cancellationToken)).IsEqualTo("2026.2.0");
        }
    }

    private static IEnumerable<string> GetInstalledFiles(InstalledProducts products, int revitVersion)
    {
        return Directory
            .EnumerateFiles(products.GetAddinPath(revitVersion, "RevitLookup"), "*", SearchOption.AllDirectories)
            .Select(path => Path.GetFileName(path));
    }

    /// <summary>
    ///     Downloads a package of the release 2027.0.4 to the folder of the test.
    /// </summary>
    private async Task<string> DownloadAsync(string fileName, CancellationToken cancellationToken)
    {
        using var client = new HttpClient();
        var content = await client.GetByteArrayAsync($"https://github.com/lookup-foundation/RevitLookup/releases/download/2027.0.4/{fileName}", cancellationToken);
        var path = Path.Combine(_content.Root.FullName, fileName);
        await File.WriteAllBytesAsync(path, content, cancellationToken);

        return path;
    }
}
