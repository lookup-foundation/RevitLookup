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

using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;

namespace RevitLookup.Playground.Tests.GitHub;

internal sealed class GitHubServerTests
{
    [Test]
    public async Task Health_EmulatedFailure_IsHealthy(CancellationToken cancellationToken)
    {
        // Arrange
        await using var server = await GitHubServer.StartAsync(cancellationToken);
        server.Settings = new GitHubSettings { Delay = TimeSpan.FromHours(1), Error = ResponseError.Connection };
        using var client = new HttpClient();
        client.BaseAddress = server.Address;

        // Act
        var health = await client.GetStringAsync("health", cancellationToken);

        // Assert
        await Assert.That(health).IsEqualTo("Healthy").Because("the emulators start only after this answer");
    }
}
