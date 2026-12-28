using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModularPipelines.Attributes;

namespace Build.Komac;

/// <summary>
///     Provides the registration of the Komac commands in the pipeline.
/// </summary>
public static class KomacRegistration
{
    /// <summary>
    ///     Adds the Komac commands to the specified <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
    /// <remarks>
    ///     ModularPipelines calls the method when it builds the pipeline.
    ///     The method name defines the <c>context.Tools.Komac</c> property that returns <see cref="IKomac" />.
    /// </remarks>
    [ModularPipelinesIntegration]
    public static IServiceCollection RegisterKomacContext(IServiceCollection services)
    {
        services.TryAddScoped<IKomac, KomacTool>();

        return services;
    }
}
