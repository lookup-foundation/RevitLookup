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
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Updates.Tests.Releases;

internal sealed class GitHubReleasesTests
{
    private const string SecondPageUrl = "https://api.github.com/repositories/1/releases?per_page=100&page=2";

    [Test]
    public async Task ReadPages_TwoPages_RequestsSecondPageAfterFirstOne(CancellationToken cancellationToken)
    {
        // Arrange
        var handler = new RecordingHandler(static request => request.RequestUri!.AbsoluteUri == SecondPageUrl ? CreateResponse("2021.5.4") : CreateResponse("2027.1.0", nextPageUrl: SecondPageUrl));
        var releases = CreateReleases(handler);

        // Act
        var names = new List<string>();
        var requestCounts = new List<int>();
        await foreach (var page in releases.ReadPagesAsync(cancellationToken))
        {
            names.AddRange(page.Select(static release => release.Name));
            requestCounts.Add(handler.Requests.Count);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).IsEquivalentTo(["2027.1.0", "2021.5.4"]);
            await Assert.That(requestCounts).IsEquivalentTo([1, 2]);
            await Assert.That(handler.Requests[0].RequestUri!.AbsoluteUri).IsEqualTo("https://api.github.com/repos/lookup-foundation/RevitLookup/releases?per_page=100");
            await Assert.That(handler.Requests[0].Headers.UserAgent.ToString()).StartsWith("RevitLookup/");
        }
    }

    [Test]
    public async Task ReadPages_Release_ReturnsFilesWithChecksums(CancellationToken cancellationToken)
    {
        // Arrange
        var releases = CreateReleases(new RecordingHandler(static _ => CreateResponse("2027.1.0")));

        // Act
        var pages = new List<IReadOnlyList<PublishedRelease>>();
        await foreach (var page in releases.ReadPagesAsync(cancellationToken))
        {
            pages.Add(page);
        }

        // Assert
        var release = pages[0][0];
        using (Assert.Multiple())
        {
            await Assert.That(release.Notes).IsEqualTo("- Faster search");
            await Assert.That(release.PageUrl).IsEqualTo("https://github.com/lookup-foundation/RevitLookup/releases/tag/2027.1.0");
            await Assert.That(release.IsPreview).IsFalse();
            await Assert.That(release.Files).IsEquivalentTo(
            [
                new PublishedFile { Name = "RevitLookup-2027.1.0-SingleUser.msi", Size = 4911104, Sha256 = "4604d46d", DownloadUrl = "https://github.com/lookup-foundation/RevitLookup/releases/download/2027.1.0/RevitLookup-2027.1.0-SingleUser.msi" },
                new PublishedFile { Name = "RevitLookup.bundle.zip", Size = 100, DownloadUrl = "https://github.com/lookup-foundation/RevitLookup/releases/download/2027.1.0/RevitLookup.bundle.zip" }
            ]);
        }
    }

    [Test]
    [Arguments(HttpStatusCode.Forbidden)]
    [Arguments(HttpStatusCode.ServiceUnavailable)]
    public async Task ReadPages_ErrorOfServer_ThrowsWithStatusCode(HttpStatusCode statusCode, CancellationToken cancellationToken)
    {
        // Arrange
        var releases = CreateReleases(new RecordingHandler(_ => new HttpResponseMessage(statusCode)));

        // Act
        var exception = await Assert.That(async () => await releases.ReadPagesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken).MoveNextAsync()).Throws<HttpRequestException>();

        // Assert
        await Assert.That(exception!.StatusCode).IsEqualTo(statusCode);
    }

    [Test]
    public async Task Open_PublishedFile_ReturnsItsContent(CancellationToken cancellationToken)
    {
        // Arrange
        byte[] content = [1, 2, 3];
        var file = new PublishedFile { Name = "package.msi", Size = content.Length, DownloadUrl = "https://example.com/package.msi" };
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });

        // Act
        await using var stream = await CreateReleases(handler).OpenAsync(file, cancellationToken);
        using var destination = new MemoryStream();
        await stream.CopyToAsync(destination, cancellationToken);

        // Assert
        await Assert.That(destination.ToArray()).IsEquivalentTo(content);
        await Assert.That(handler.Requests[0].RequestUri!.AbsoluteUri).IsEqualTo(file.DownloadUrl);
    }

    [Test]
    public async Task AddGitHubReleases_AddressOfOtherServer_SendsRequestThere(CancellationToken cancellationToken)
    {
        // Arrange
        var handler = new RecordingHandler(static _ => CreateResponse("2027.1.0"));
        var services = new ServiceCollection();
        services.Configure<GitHubOptions>(static options => options.Address = new Uri("http://127.0.0.1:5000"));
        services.AddGitHubReleases().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        // Act
        await provider.GetRequiredService<IReleaseSource>().ReadPagesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken).MoveNextAsync();

        // Assert
        await Assert.That(handler.Requests.Single().RequestUri!.AbsoluteUri).IsEqualTo("http://127.0.0.1:5000/repos/lookup-foundation/RevitLookup/releases?per_page=100");
    }

    private static GitHubReleases CreateReleases(HttpMessageHandler handler)
    {
        return new GitHubReleases(new HttpClient(handler) { BaseAddress = new Uri(GitHubOptions.DefaultAddress) });
    }

    private static HttpResponseMessage CreateResponse(string name, string? nextPageUrl = null)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($$"""
                                          [
                                            {
                                              "tag_name": "{{name}}",
                                              "body": "- Faster search",
                                              "html_url": "https://github.com/lookup-foundation/RevitLookup/releases/tag/{{name}}",
                                              "prerelease": false,
                                              "published_at": "2026-12-14T08:30:00Z",
                                              "assets": [
                                                { "name": "RevitLookup-{{name}}-SingleUser.msi", "size": 4911104, "digest": "sha256:4604d46d", "browser_download_url": "https://github.com/lookup-foundation/RevitLookup/releases/download/{{name}}/RevitLookup-{{name}}-SingleUser.msi" },
                                                { "name": "RevitLookup.bundle.zip", "size": 100, "digest": null, "browser_download_url": "https://github.com/lookup-foundation/RevitLookup/releases/download/{{name}}/RevitLookup.bundle.zip" }
                                              ]
                                            }
                                          ]
                                          """)
        };

        if (nextPageUrl is not null)
        {
            response.Headers.Add("Link", $"<{nextPageUrl}>; rel=\"next\", <{nextPageUrl}>; rel=\"last\"");
        }

        return response;
    }

    /// <summary>
    ///     Returns the responses of the test and records the requests.
    /// </summary>
    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> createResponse) : HttpMessageHandler
    {
        /// <summary>
        ///     Gets the requests in their order.
        /// </summary>
        public List<HttpRequestMessage> Requests { get; } = [];

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);

            return Task.FromResult(createResponse(request));
        }
    }
}
