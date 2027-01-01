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

using RevitLookup.Playground.GitHub.Settings;

namespace RevitLookup.Playground.GitHub;

/// <summary>
///     Represents the emulated GitHub in the process of its client.
/// </summary>
/// <remarks><see cref="DisposeAsync" /> stops the server and closes its connections.</remarks>
internal sealed class GitHubServer : IAsyncDisposable
{
    private readonly WebApplication _application;

    private GitHubServer(WebApplication application)
    {
        _application = application;
        Address = new Uri(application.Urls.Single());
    }

    /// <summary>
    ///     Gets the address before the path of a request.
    /// </summary>
    public Uri Address { get; }

    /// <summary>
    ///     Gets or sets the releases and the errors of the next responses.
    /// </summary>
    public GitHubSettings Settings
    {
        get => _application.Services.GetRequiredService<GitHubSettingsStore>().Current;
        set => _application.Services.GetRequiredService<GitHubSettingsStore>().Current = value;
    }

    /// <summary>
    ///     Starts the server on a free port of this computer.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the start.</param>
    /// <returns>
    ///     A task that represents the asynchronous start.
    ///     The task result contains the started server.
    /// </returns>
    public static async Task<GitHubServer> StartAsync(CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(GitHubServer).Assembly.GetName().Name,
            ContentRootPath = AppContext.BaseDirectory,
            EnvironmentName = Environments.Development
        });

        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        var application = GitHubApplication.Build(builder);
        await application.StartAsync(cancellationToken);

        return new GitHubServer(application);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _application.DisposeAsync();
    }
}
