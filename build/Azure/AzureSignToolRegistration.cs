using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModularPipelines.Attributes;

namespace Build.Azure;

/// <summary>
///     Provides the registration of the AzureSignTool commands in the pipeline.
/// </summary>
public static class AzureSignToolRegistration
{
    /// <summary>
    ///     Adds the AzureSignTool commands to the specified <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
    /// <remarks>
    ///     ModularPipelines calls the method when it builds the pipeline.
    ///     The method name defines the <c>context.Tools.AzureSignTool</c> property that returns <see cref="IAzureSignTool" />.
    /// </remarks>
    [ModularPipelinesIntegration]
    public static IServiceCollection RegisterAzureSignToolContext(IServiceCollection services)
    {
        services.TryAddScoped<IAzureSignTool, AzureSignTool>();

        return services;
    }
}
