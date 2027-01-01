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

using System.Net.Mime;
using System.Text;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;

namespace RevitLookup.Playground.Tests.GitHub.Settings;

internal sealed class GitHubSettingsEndpointsTests
{
    private const string Json = """{"hasNewVersion":true,"delay":"00:00:05","error":"Connection"}""";

    [Test]
    public async Task ReplaceSettings_Json_AppliesToServer(CancellationToken cancellationToken)
    {
        // Arrange
        await using var server = await GitHubServer.StartAsync(cancellationToken);
        using var client = new HttpClient();
        client.BaseAddress = server.Address;
        using var content = new StringContent(Json, Encoding.UTF8, MediaTypeNames.Application.Json);

        // Act
        using var response = await client.PutAsync("emulator/settings", content, cancellationToken);
        var settings = await client.GetStringAsync("emulator/settings", cancellationToken);

        // Assert
        await Assert.That(server.Settings).IsEqualTo(new GitHubSettings { HasNewVersion = true, Delay = TimeSpan.FromSeconds(5), Error = ResponseError.Connection });
        await Assert.That(settings).IsEqualTo(Json);
    }
}
