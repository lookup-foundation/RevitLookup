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

using Installer.Msi.Abstractions.WindowsInstaller;

namespace Installer.Msi.Abstractions.Tests.WindowsInstaller;

internal sealed class MsiVersionTests
{
    [Test]
    [Arguments("2021.5.4", "21.5.4")]
    [Arguments("2027.0.4", "27.0.4")]
    [Arguments("2027.1.0-preview.1", "27.1.0")]
    public async Task Parse_VersionOfRevitLookup_ReturnsTwoDigitMajorNumber(string version, string productVersion)
    {
        await Assert.That(MsiVersion.Parse(version).ToString()).IsEqualTo(productVersion);
    }

    [Test]
    [Arguments("")]
    [Arguments("2027")]
    [Arguments("2027.0")]
    [Arguments("2027.0.4.1")]
    [Arguments("v2027.0.4")]
    public async Task Parse_VersionWithoutThreeNumbers_ThrowsArgumentException(string version)
    {
        await Assert.That(() => MsiVersion.Parse(version)).Throws<ArgumentException>();
    }
}
