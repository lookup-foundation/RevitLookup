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

using Build.Pipeline;
using Build.Pipeline.Packaging;
using Microsoft.Extensions.Options;

namespace Build.Tests.Packaging;

internal sealed class UpgradeCodesTests
{
    [Test]
    [Arguments("Release.R21", "9B7FD05D-C782-4538-A5D3-04B64AE81FE4")]
    [Arguments("Release.R22", "207733B1-1BEA-4603-99EA-EA1E87077F60")]
    [Arguments("Release.R23", "2179ECCB-0ED3-4FFF-907D-01C9D57AD20D")]
    [Arguments("Release.R24", "2E347D52-D08D-4624-8909-3679D75B9C1D")]
    [Arguments("Release.R25", "5182B068-1BE3-42A9-B91D-BF4BEEE81680")]
    [Arguments("Release.R26", "468ECD03-68D6-4D99-B04C-13D72AB47CBC")]
    [Arguments("Release.R27", "8CCB4872-7F50-43C9-B3FE-50FEF55F96F4")]
    public async Task UpgradeCodes_ReleasedVersionOfRevit_IsCodeOfInstalledProduct(string configuration, string upgradeCode)
    {
        var options = BuildSettings.Read<InstallerOptions>(InstallerOptions.ConfigurationSectionName);

        await Assert.That(options.UpgradeCodes[configuration]).IsEqualTo(new Guid(upgradeCode));
    }

    [Test]
    public async Task Validate_VersionWithoutUpgradeCode_Fails()
    {
        var result = Validate(new Dictionary<string, Guid>
        {
            ["Release.R26"] = Guid.NewGuid()
        });

        await Assert.That(result.Failures!).HasSingleItem();
        await Assert.That(result.FailureMessage).Contains("Release.R27");
    }

    [Test]
    public async Task Validate_SameUpgradeCodeForTwoVersions_Fails()
    {
        var upgradeCode = Guid.NewGuid();
        var result = Validate(new Dictionary<string, Guid>
        {
            ["Release.R26"] = upgradeCode,
            ["Release.R27"] = upgradeCode
        });

        await Assert.That(result.Failures!).HasSingleItem();
        await Assert.That(result.FailureMessage).Contains("'Release.R26' and 'Release.R27'");
    }

    private static ValidateOptionsResult Validate(Dictionary<string, Guid> upgradeCodes)
    {
        var buildOptions = new BuildOptions
        {
            Versions = new Dictionary<string, string>
            {
                ["Release.R26"] = "2026.1.4",
                ["Release.R27"] = "2027.0.4"
            }
        };

        return new UpgradeCodesValidator(Options.Create(buildOptions)).Validate(null, new InstallerOptions { UpgradeCodes = upgradeCodes });
    }
}
