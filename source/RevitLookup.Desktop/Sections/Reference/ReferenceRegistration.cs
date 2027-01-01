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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Sections.Reference.Elements;
using RevitLookup.Desktop.Sections.Reference.Identifiers;

namespace RevitLookup.Desktop.Sections.Reference;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the identifiers of the Revit API.
/// </summary>
internal static class ReferenceRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the identifiers of the running Revit, the search for their elements, and their section to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>All windows share the identifiers, because Revit returns the same ones until its end. Each window has its own search.</remarks>
        public IServiceCollection AddReference()
        {
            services.AddSingleton<IdentifierCatalog>();
            services.AddScoped<ElementsViewModel>();
            services.AddSection<ReferenceView, ReferenceViewModel>();

            return services;
        }
    }
}
