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
using Build.Pipeline.Publishing;
using Microsoft.Extensions.Options;

namespace Build.Tests.Publishing;

internal sealed class ReleaseVersionValidatorTests
{
    [Test]
    [Arguments("2027.0.4", "2027.0.4", true)]
    [Arguments("2027.0.4-preview.1", "2027.0.4", true)]
    [Arguments("2027.0.4-preview.1", "2027.0.4-preview.1", true)]
    [Arguments("2027.0.4", "2027.0.4-preview.1", false)]
    [Arguments("2027.0.5", "2027.0.4", false)]
    public async Task Validate_VersionOfRelease_RequiresVersionOfAddin(string releaseVersion, string addinVersion, bool isValid)
    {
        // Arrange
        var buildOptions = new BuildOptions
        {
            Versions = new Dictionary<string, string>
            {
                ["Release.R27"] = addinVersion
            }
        };

        // Act
        var result = new ReleaseVersionValidator(Options.Create(buildOptions)).Validate(null, new PublishOptions { Version = releaseVersion });

        // Assert
        await Assert.That(result.Succeeded).IsEqualTo(isValid);
    }
}
