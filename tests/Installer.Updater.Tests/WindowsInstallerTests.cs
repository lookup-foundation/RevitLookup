namespace Installer.Updater.Tests;

internal sealed class WindowsInstallerTests
{
    [Test]
    public async Task CreateStartInfo_Package_InstallsWithoutWindowAndRestart()
    {
        // Act
        var startInfo = WindowsInstaller.CreateStartInfo("package with spaces.msi", "install.log");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(startInfo.FileName).EndsWith("msiexec.exe");
            await Assert.That(string.Join('|', startInfo.ArgumentList)).IsEqualTo("/i|package with spaces.msi|/quiet|/norestart|/L*v|install.log");
            await Assert.That(startInfo.UseShellExecute).IsFalse();
        }
    }
}
