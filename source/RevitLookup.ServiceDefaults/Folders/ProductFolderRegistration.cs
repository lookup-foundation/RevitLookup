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

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace RevitLookup.ServiceDefaults.Folders;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the folder of the product.
/// </summary>
public static class ProductFolderRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the validated <see cref="ProductFolderOptions" /> and the <see cref="ProductFolders" /> to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="configuration">The configuration with the section of the options.</param>
        /// <param name="environmentName">The name of the environment, which selects the folder without a configured name.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddProductFolder(IConfiguration configuration, string environmentName)
        {
            services.AddOptionsWithValidateOnStart<ProductFolderOptions>()
                .Configure(options => options.Name = ProductFolderOptions.GetName(environmentName))
                .Bind(configuration.GetSection(ProductFolderOptions.ConfigurationSectionName));

            services.AddSingleton<IValidateOptions<ProductFolderOptions>, ProductFolderOptionsValidator>();

            return services.AddSingleton(static provider => ProductFolders.Create(provider.GetRequiredService<IOptions<ProductFolderOptions>>().Value));
        }
    }
}
