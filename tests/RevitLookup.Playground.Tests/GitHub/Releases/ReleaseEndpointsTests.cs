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

using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.GitHub.Releases;

internal sealed class ReleaseEndpointsTests : IAsyncDisposable
{
    private const string ReleasesPath = "repos/lookup-foundation/RevitLookup/releases";
    private const string InstallerPath = "lookup-foundation/RevitLookup/releases/download/1.0.0/RevitLookup-1.0.0-SingleUser.msi";

    private HttpClient _client = null!;
    private GitHubServer _server = null!;

    [Before(Test)]
    public async Task StartServerAsync(CancellationToken cancellationToken)
    {
        _server = await GitHubServer.StartAsync(cancellationToken);
        _client = new HttpClient { BaseAddress = _server.Address };
    }

    [Test]
    public async Task ListReleases_Release_HasFieldsOfGitHub(CancellationToken cancellationToken)
    {
        // Act
        using var response = await ListReleasesAsync(string.Empty, cancellationToken);

        // Assert
        var release = response.RootElement[0];
        var asset = release.GetProperty("assets")[1];
        using (Assert.Multiple())
        {
            await Assert.That(release.GetProperty("tag_name").GetString()).IsEqualTo("1.0.0");
            await Assert.That(release.GetProperty("html_url").GetString()).IsEqualTo("https://github.com/lookup-foundation/RevitLookup/releases/tag/1.0.0");
            await Assert.That(release.GetProperty("published_at").GetDateTimeOffset()).IsEqualTo(new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero));
            await Assert.That(release.GetProperty("prerelease").GetBoolean()).IsFalse();
            await Assert.That(release.GetProperty("body").GetString()).IsNotEmpty();
            await Assert.That(asset.GetProperty("name").GetString()).IsEqualTo("RevitLookup-1.0.0-SingleUser.msi");
            await Assert.That(asset.GetProperty("size").GetInt32()).IsEqualTo(4_900_000);
            await Assert.That(asset.GetProperty("digest").GetString()).StartsWith("sha256:");
            await Assert.That(asset.GetProperty("browser_download_url").GetString()).IsEqualTo($"{_server.Address}{InstallerPath}");
        }
    }

    [Test]
    [Arguments("?per_page=2", new[] { "1.0.0", "0.9.0" }, "<{0}?per_page=2&page=2>; rel=\"next\", <{0}?per_page=2&page=3>; rel=\"last\"")]
    [Arguments("?per_page=2&page=3", new[] { "0.6.0" }, null)]
    [Arguments("?per_page=2&page=4", new string[0], null)]
    public async Task ListReleases_Page_HasLinkToNextOne(string query, string[] expectedNames, string? expectedLink, CancellationToken cancellationToken)
    {
        // Act
        using var response = await _client.GetAsync($"{ReleasesPath}{query}", cancellationToken);
        using var releases = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        // Assert
        var link = response.Headers.TryGetValues("Link", out var values) ? values.Single() : null;
        await Assert.That(ReadNames(releases)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
        await Assert.That(link).IsEqualTo(expectedLink?.Replace("{0}", $"{_server.Address}{ReleasesPath}", StringComparison.Ordinal));
    }

    [Test]
    [Arguments(ResponseError.RequestLimit, HttpStatusCode.Forbidden)]
    [Arguments(ResponseError.ServerError, HttpStatusCode.InternalServerError)]
    [Arguments(ResponseError.DamagedFile, HttpStatusCode.OK)]
    public async Task ListReleases_Error_HasItsStatus(ResponseError error, HttpStatusCode expectedStatus, CancellationToken cancellationToken)
    {
        // Arrange
        _server.Settings = new GitHubSettings { Error = error };

        // Act
        using var response = await _client.GetAsync(ReleasesPath, cancellationToken);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
    }

    [Test]
    [Arguments(ResponseError.None, true)]
    [Arguments(ResponseError.DamagedFile, false)]
    public async Task Download_Installer_MatchesChecksumOfRelease(ResponseError error, bool isEqual, CancellationToken cancellationToken)
    {
        // Arrange
        using var releases = await ListReleasesAsync(string.Empty, cancellationToken);
        var digest = releases.RootElement[0].GetProperty("assets")[1].GetProperty("digest").GetString();
        _server.Settings = new GitHubSettings { Error = error };

        // Act
        var content = await _client.GetByteArrayAsync(InstallerPath, cancellationToken);

        // Assert
        await Assert.That(content.Length).IsEqualTo(4_900_000);
        await Assert.That($"sha256:{Convert.ToHexStringLower(SHA256.HashData(content))}" == digest).IsEqualTo(isEqual);
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _server.DisposeAsync();
    }

    private async Task<JsonDocument> ListReleasesAsync(string query, CancellationToken cancellationToken)
    {
        return JsonDocument.Parse(await _client.GetStringAsync($"{ReleasesPath}{query}", cancellationToken));
    }

    private static IEnumerable<string> ReadNames(JsonDocument releases)
    {
        return releases.RootElement.EnumerateArray().Select(static release => release.GetProperty("tag_name").GetString()!);
    }
}
