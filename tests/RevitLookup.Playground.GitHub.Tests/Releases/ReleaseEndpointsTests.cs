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
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground.GitHub.Settings;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.GitHub.Tests.Releases;

internal sealed class ReleaseEndpointsTests : IDisposable
{
    private const string ReleasesPath = "repos/lookup-foundation/RevitLookup/releases";
    private const string InstallerPath = "lookup-foundation/RevitLookup/releases/download/1.0.0/RevitLookup-1.0.0-SingleUser.msi";

    private readonly HttpClient _client;
    private readonly GitHubServer _server;
    private readonly DelayTimeProvider _timeProvider = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="ReleaseEndpointsTests" /> class.
    /// </summary>
    public ReleaseEndpointsTests()
    {
        _server = GitHubServer.Start(_timeProvider);
        _client = new HttpClient { BaseAddress = _server.Address };
    }

    [Test]
    public async Task ListReleases_Release_HasFieldsOfGitHub(CancellationToken cancellationToken)
    {
        // Act
        using var response = await ListReleasesAsync("", cancellationToken);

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
    [Arguments(false, new[] { "1.0.0", "0.9.0", "0.8.0", "0.7.0", "0.6.0" })]
    [Arguments(true, new[] { "1.1.0", "1.0.0", "0.9.0", "0.8.0", "0.7.0", "0.6.0" })]
    public async Task ListReleases_NewVersion_IsFirst(bool hasNewVersion, string[] expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        _server.Settings = new GitHubSettings { HasNewVersion = hasNewVersion };

        // Act
        using var response = await ListReleasesAsync("?per_page=100", cancellationToken);

        // Assert
        await Assert.That(ReadNames(response)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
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
    public async Task ListReleases_ConnectionErrorAfterResponse_FailsAfterOneDelay(CancellationToken cancellationToken)
    {
        // Arrange
        using var previousResponse = await ListReleasesAsync("", cancellationToken);
        _server.Settings = new GitHubSettings { Delay = TimeSpan.FromSeconds(5) };
        var response = _client.GetAsync(ReleasesPath, cancellationToken);
        await WaitForDelayAsync(TimeSpan.FromSeconds(5), cancellationToken);

        // Act
        _server.Settings = _server.Settings with { Error = ResponseError.Connection };
        _timeProvider.Advance(TimeSpan.FromSeconds(5));

        // Assert
        var exception = await Assert.That(async () => await response).Throws<HttpRequestException>();
        await Assert.That(exception!.StatusCode).IsNull();
    }

    [Test]
    [Arguments(ResponseError.None, true)]
    [Arguments(ResponseError.DamagedFile, false)]
    public async Task Download_Installer_MatchesChecksumOfRelease(ResponseError error, bool isEqual, CancellationToken cancellationToken)
    {
        // Arrange
        using var releases = await ListReleasesAsync("", cancellationToken);
        var digest = releases.RootElement[0].GetProperty("assets")[1].GetProperty("digest").GetString();
        _server.Settings = new GitHubSettings { Error = error };

        // Act
        var content = await _client.GetByteArrayAsync(InstallerPath, cancellationToken);

        // Assert
        await Assert.That(content.Length).IsEqualTo(4_900_000);
        await Assert.That($"sha256:{Convert.ToHexStringLower(SHA256.HashData(content))}" == digest).IsEqualTo(isEqual);
    }

    [Test]
    public async Task Download_ConnectionErrorDuringDownload_StopsContent(CancellationToken cancellationToken)
    {
        // Arrange
        _server.Settings = new GitHubSettings { Delay = TimeSpan.FromSeconds(5) };
        using var response = await _client.GetAsync(InstallerPath, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);

        // The file has 100 parts
        await WaitForDelayAsync(TimeSpan.FromMilliseconds(50), cancellationToken);

        // Act
        _server.Settings = _server.Settings with { Error = ResponseError.Connection };
        _timeProvider.Advance(TimeSpan.FromSeconds(5));

        // Assert
        await Assert.That(response.Content.Headers.ContentLength).IsEqualTo(4_900_000);
        await Assert.That(async () => await content.CopyToAsync(Stream.Null, cancellationToken)).Throws<IOException>();
    }

    [Test]
    public async Task Download_UnpublishedVersion_IsNotFound(CancellationToken cancellationToken)
    {
        // Act
        using var response = await _client.GetAsync("lookup-foundation/RevitLookup/releases/download/1.1.0/RevitLookup-1.1.0-SingleUser.msi", cancellationToken);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
    }

    private async Task<JsonDocument> ListReleasesAsync(string query, CancellationToken cancellationToken)
    {
        return JsonDocument.Parse(await _client.GetStringAsync($"{ReleasesPath}{query}", cancellationToken));
    }

    private async Task WaitForDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        // The server starts the delay on another thread
        while (!_timeProvider.HasStarted(delay))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }

    private static IEnumerable<string> ReadNames(JsonDocument releases)
    {
        return releases.RootElement.EnumerateArray().Select(static release => release.GetProperty("tag_name").GetString()!);
    }
}
