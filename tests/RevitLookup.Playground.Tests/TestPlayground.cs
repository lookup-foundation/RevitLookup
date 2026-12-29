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

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;

namespace RevitLookup.Playground.Tests;

/// <summary>
///     Represents the model of the playground. The model starts no resource and no dashboard.
/// </summary>
internal sealed class TestPlayground : IAsyncDisposable
{
    /// <summary>
    ///     The address at which the dashboard receives the logs.
    /// </summary>
    public const string TelemetryEndpoint = "http://localhost:19262";

    private readonly DistributedApplication _application;
    private readonly DistributedApplicationExecutionContext _executionContext;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TestPlayground" /> class.
    /// </summary>
    /// <param name="addResources">The action that adds the resources.</param>
    public TestPlayground(Action<IDistributedApplicationBuilder> addResources)
    {
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions { DisableDashboard = true });
        builder.Configuration["ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL"] = TelemetryEndpoint;
        addResources(builder);

        _application = builder.Build();
        _executionContext = _application.Services.GetRequiredService<DistributedApplicationExecutionContext>();
    }

    /// <summary>
    ///     Finds the resources of a type.
    /// </summary>
    /// <typeparam name="TResource">The type of the resources.</typeparam>
    /// <returns>The resources in the order of their addition.</returns>
    public IReadOnlyList<TResource> GetResources<TResource>() where TResource : IResource
    {
        return [.. _application.Services.GetRequiredService<DistributedApplicationModel>().Resources.OfType<TResource>()];
    }

    /// <summary>
    ///     Reads the variables that a resource receives at its start.
    /// </summary>
    /// <param name="resource">The resource.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the values by the names of the variables.
    /// </returns>
    public async Task<IReadOnlyDictionary<string, string>> ReadEnvironmentAsync(IResource resource, CancellationToken cancellationToken)
    {
        var configuration = await ExecutionConfigurationBuilder.Create(resource)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(_executionContext, cancellationToken: cancellationToken);

        return configuration.EnvironmentVariables.ToDictionary();
    }

    /// <summary>
    ///     Reads the command line of a resource.
    /// </summary>
    /// <param name="resource">The resource.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the arguments.
    /// </returns>
    public async Task<IReadOnlyList<string>> ReadArgumentsAsync(IResource resource, CancellationToken cancellationToken)
    {
        var configuration = await ExecutionConfigurationBuilder.Create(resource)
            .WithArgumentsConfig()
            .BuildAsync(_executionContext, cancellationToken: cancellationToken);

        return [.. configuration.Arguments.Select(static argument => argument.Value)];
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _application.DisposeAsync();
    }
}
