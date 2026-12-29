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
using Microsoft.AspNetCore.Mvc;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Playground.GitHub.Settings;

namespace RevitLookup.Playground.GitHub.Releases;

/// <summary>
///     Contains extension members for <see cref="IEndpointRouteBuilder" /> to return the releases as GitHub does.
/// </summary>
internal static class ReleaseEndpoints
{
    /// <summary>
    ///     The number of releases on a page of a request without <c>per_page</c>.
    /// </summary>
    /// <remarks>Both sizes are those of the <see href="https://docs.github.com/en/rest/releases/releases#list-releases">list of releases</see>.</remarks>
    private const int DefaultPageSize = 30;

    private const int MaximumPageSize = 100;

    // The progress of a download changes in each percent
    private const int PartCount = 100;

    /// <summary>
    ///     Defines extensions for <see cref="IEndpointRouteBuilder" />.
    /// </summary>
    /// <param name="builder">The <see cref="IEndpointRouteBuilder" /> to add the routes to.</param>
    extension(IEndpointRouteBuilder builder)
    {
        /// <summary>
        ///     Maps the routes of the releases and of their files.
        /// </summary>
        public void MapReleases()
        {
            builder.MapGet("/repos/lookup-foundation/RevitLookup/releases", ListReleasesAsync);
            builder.MapGet($"{ReleaseCatalog.PagePath}/download/{{tag}}/{{fileName}}", DownloadAsync);
        }
    }

    private static async Task<IResult> ListReleasesAsync(HttpContext context, GitHubSettingsStore settings, TimeProvider timeProvider, [FromQuery(Name = "per_page")] int pageSize = DefaultPageSize, int page = 1)
    {
        await Task.Delay(settings.Current.Delay, timeProvider, context.RequestAborted);

        if (CreateFailure(context, settings.Current.Error) is { } failure)
        {
            return failure;
        }

        var address = $"{context.Request.Scheme}://{context.Request.Host}";
        var size = Math.Clamp(pageSize, 1, MaximumPageSize);
        var pages = ReleaseCatalog.CreateReleases(address, settings.Current.HasNewVersion).Chunk(size).ToArray();

        if (page < pages.Length)
        {
            var url = $"{address}{context.Request.Path}?per_page={size}&page=";
            context.Response.Headers.Link = $"<{url}{page + 1}>; rel=\"next\", <{url}{pages.Length}>; rel=\"last\"";
        }

        IReadOnlyList<GitHubRelease> releases = pages.ElementAtOrDefault(page - 1) ?? [];

        return TypedResults.Json(releases, GitHubJsonContext.Default.IReadOnlyListGitHubRelease);
    }

    private static async Task<IResult> DownloadAsync(string tag, string fileName, HttpContext context, GitHubSettingsStore settings, TimeProvider timeProvider)
    {
        if (CreateFailure(context, settings.Current.Error) is { } failure)
        {
            return failure;
        }

        if (!ReleaseCatalog.CreateReleases(address: "", settings.Current.HasNewVersion).Any(release => release.TagName == tag && release.Assets.Any(asset => asset.Name == fileName)))
        {
            return TypedResults.NotFound();
        }

        context.Response.ContentType = MediaTypeNames.Application.Octet;
        context.Response.ContentLength = ReleaseCatalog.InstallerSize;
        await context.Response.Body.FlushAsync(context.RequestAborted);

        var content = new byte[ReleaseCatalog.InstallerSize / PartCount];
        content[0] = settings.Current.Error is ResponseError.DamagedFile ? byte.MaxValue : (byte)0;

        for (var part = 0; part < PartCount; part++)
        {
            await Task.Delay(settings.Current.Delay / PartCount, timeProvider, context.RequestAborted);

            if (settings.Current.Error is ResponseError.Connection)
            {
                context.Abort();

                break;
            }

            await context.Response.Body.WriteAsync(content, context.RequestAborted);
        }

        return TypedResults.Empty;
    }

    private static IResult? CreateFailure(HttpContext context, ResponseError error)
    {
        switch (error)
        {
            case ResponseError.Connection:
                context.Abort();

                return TypedResults.Empty;
            case ResponseError.RequestLimit:
                context.Response.Headers["x-ratelimit-remaining"] = "0";

                return TypedResults.StatusCode(StatusCodes.Status403Forbidden);
            case ResponseError.ServerError:
                return TypedResults.StatusCode(StatusCodes.Status500InternalServerError);
            default:
                return null;
        }
    }
}
