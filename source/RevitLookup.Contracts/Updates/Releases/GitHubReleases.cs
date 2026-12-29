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
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Contracts.Updates.Releases;

/// <summary>
///     Reads the releases of RevitLookup on GitHub.
/// </summary>
/// <remarks>GitHub permits <see href="https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api">60 requests per hour</see> from one network without an account.</remarks>
internal sealed class GitHubReleases : IReleaseSource
{
    private const string ReleasesPath = "repos/lookup-foundation/RevitLookup/releases?per_page=100";
    private const string ApiVersion = "2026-03-10";
    private const string NextPageRelation = "rel=\"next\"";

    private readonly HttpClient _client;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GitHubReleases" /> class.
    /// </summary>
    /// <param name="address">The address from <see cref="GitHubOptions.Address" />.</param>
    /// <param name="handler">The handler that sends the requests.</param>
    /// <remarks>The update service limits the time of a request.</remarks>
    public GitHubReleases(Uri address, HttpMessageHandler handler)
    {
        _client = new HttpClient(handler) { BaseAddress = address, Timeout = Timeout.InfiniteTimeSpan };
        _client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("RevitLookup", ProductVersion.Current));
    }

    /// <summary>
    ///     Creates the source with the proxy of Windows.
    /// </summary>
    /// <param name="address">The address from <see cref="GitHubOptions.Address" />.</param>
    /// <returns>The source.</returns>
    public static GitHubReleases Create(Uri address)
    {
        return new GitHubReleases(address, new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            // The proxy of a company can require the account of the user
            DefaultProxyCredentials = CredentialCache.DefaultCredentials
        });
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<IReadOnlyList<PublishedRelease>> ReadPagesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var url = ReleasesPath;

        while (url is not null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            request.Headers.Add("X-GitHub-Api-Version", ApiVersion);

            using var response = await _client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var releases = await response.Content.ReadFromJsonAsync(GitHubJsonContext.Default.IReadOnlyListGitHubRelease, cancellationToken).ConfigureAwait(false);

            yield return [.. releases!.Select(static release => release.ToPublishedRelease())];

            url = FindNextPage(response.Headers);
        }
    }

    /// <inheritdoc />
    public async Task<Stream> OpenAsync(PublishedFile file, CancellationToken cancellationToken)
    {
        var response = await _client.GetAsync(file.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

        try
        {
            response.EnsureSuccessStatusCode();

            // The disposal of the stream closes the connection of the response
            return await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static string? FindNextPage(HttpResponseHeaders headers)
    {
        if (!headers.TryGetValues("Link", out var values))
        {
            return null;
        }

        return values
            .SelectMany(static value => value.Split(','))
            .Where(static link => link.EndsWith(NextPageRelation, StringComparison.Ordinal))
            .Select(static link => link[(link.IndexOf('<') + 1)..link.IndexOf('>')])
            .FirstOrDefault();
    }
}
