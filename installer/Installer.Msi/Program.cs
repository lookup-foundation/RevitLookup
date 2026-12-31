using System.Text.Json;
using Installer.Msi;
using Installer.Msi.Abstractions.Installation;
using Installer.Msi.Abstractions.Serialization;
using Installer.Msi.Layouts;

if (args is not [var manifestPath])
{
    throw new ArgumentException("Cannot create the installer. The path of the installer manifest is not specified.");
}

var manifestFile = new FileInfo(manifestPath);
await using var manifestStream = manifestFile.OpenRead();
var manifest = JsonSerializer.Deserialize(manifestStream, InstallerJsonContext.Default.InstallerManifest) ?? throw new InvalidDataException($"Cannot create the installer. The manifest '{manifestFile.FullName}' contains the JSON null literal in place of an object.");
var contentRoot = manifestFile.Directory!;

foreach (var installationMode in Enum.GetValues<InstallationMode>())
{
    var package = manifest.CreatePackageLayout(contentRoot, installationMode);
    package.AddDialogs();
    await package.CompileAsync();
}
