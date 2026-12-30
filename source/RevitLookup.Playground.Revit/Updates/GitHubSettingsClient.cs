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

using System.Net.Http.Json;
using System.Net.Sockets;
using RevitLookup.Playground.GitHub.Settings;

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Reads and replaces the settings of the emulated GitHub.
/// </summary>
/// <param name="address">The address of the server.</param>
internal sealed class GitHubSettingsClient(Uri address) : IDisposable
{
    private readonly HttpClient _client = new() { BaseAddress = address, Timeout = TimeSpan.FromSeconds(10) };

    /// <summary>
    ///     Gets or initializes the time after which a request without a response fails.
    /// </summary>
    /// <remarks>
    ///     The default is the <see href="https://learn.microsoft.com/dotnet/core/resilience/http-resilience#standard-resilience-handler-defaults">attempt timeout</see> of the standard resilience handler.
    ///     A server that stops can <see href="https://github.com/dotnet/runtime/issues/138140">accept a connection without a response</see>.
    /// </remarks>
    public TimeSpan Timeout
    {
        get => _client.Timeout;
        init => _client.Timeout = value;
    }

    /// <summary>
    ///     Reads the settings.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the settings.
    /// </returns>
    /// <exception cref="HttpRequestException">The server isn't available.</exception>
    /// <exception cref="IOException">The server closed the connection before the end of the response.</exception>
    /// <exception cref="SocketException">The server closed the connection immediately after it accepted it.</exception>
    /// <exception cref="TaskCanceledException">The server didn't respond within <see cref="Timeout" />.</exception>
    public async Task<GitHubSettings> ReadAsync(CancellationToken cancellationToken)
    {
        return (await _client.GetFromJsonAsync(GitHubSettingsEndpoints.Path, GitHubSettingsJsonContext.Default.GitHubSettings, cancellationToken))!;
    }

    /// <summary>
    ///     Replaces the settings.
    /// </summary>
    /// <param name="settings">The complete settings.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    /// <exception cref="HttpRequestException">The server isn't available.</exception>
    /// <exception cref="SocketException">The server closed the connection immediately after it accepted it.</exception>
    /// <exception cref="TaskCanceledException">The server didn't respond within <see cref="Timeout" />.</exception>
    public async Task WriteAsync(GitHubSettings settings, CancellationToken cancellationToken)
    {
        using var response = await _client.PutAsJsonAsync(GitHubSettingsEndpoints.Path, settings, GitHubSettingsJsonContext.Default.GitHubSettings, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client.Dispose();
    }
}
