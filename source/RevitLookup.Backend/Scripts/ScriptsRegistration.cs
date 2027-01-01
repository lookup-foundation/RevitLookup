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

#if NET
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the scripts.
/// </summary>
public static class ScriptsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the scripts of the clients to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <typeparam name="TDocument">The type of a document.</typeparam>
        /// <param name="references">The Revit API of the scripts.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>The host also registers <see cref="IScriptTransactions{TDocument}" />.</remarks>
        public IServiceCollection AddScripts<TDocument>(ScriptReferences references) where TDocument : class
        {
            services.AddSingleton(references);
            services.AddScoped<IScripts, ScriptService<TDocument>>();

            return services;
        }
    }
}
#endif
