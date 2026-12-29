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

using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Tests.Updates.Releases;

[NotInParallel(GitHubOptions.AddressVariable)]
internal sealed class GitHubOptionsTests
{
    [Test]
    public async Task FromEnvironment_WithoutVariable_IsAddressOfGitHub()
    {
        // Act
        var options = GitHubOptions.FromEnvironment("Development");

        // Assert
        await Assert.That(options.Address.AbsoluteUri).IsEqualTo("https://api.github.com/");
    }

    [Test]
    [Arguments("Production", "https://api.github.com/")]
    [Arguments("Development", "http://localhost:5000/")]
    public async Task FromEnvironment_Variable_IsUsedOnlyOutsideProduction(string environmentName, string expectedAddress)
    {
        // Arrange
        Environment.SetEnvironmentVariable(GitHubOptions.AddressVariable, "http://localhost:5000");

        // Act
        var options = GitHubOptions.FromEnvironment(environmentName);
        Environment.SetEnvironmentVariable(GitHubOptions.AddressVariable, null);

        // Assert
        await Assert.That(options.Address.AbsoluteUri).IsEqualTo(expectedAddress);
        await Assert.That(GitHubOptions.AddressVariable).IsEqualTo("GitHub__Address");
    }
}
