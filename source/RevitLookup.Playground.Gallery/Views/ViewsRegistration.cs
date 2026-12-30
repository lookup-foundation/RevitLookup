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
using RevitLookup.Playground.Gallery.Views.Pages.Controls;
using RevitLookup.Playground.Gallery.Views.Pages.Windows;

namespace RevitLookup.Playground.Gallery.Views;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the pages.
/// </summary>
internal static class ViewsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the pages to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddGalleryViews()
        {
            services.AddScoped<SectionLayoutPage>();
            services.AddScoped<FactsPage>();
            services.AddScoped<ValuesPage>();
            services.AddScoped<ValueEditorPage>();
            services.AddScoped<ReleaseNotesPage>();
            services.AddScoped<ThemePreviewPage>();
            services.AddScoped<GeometryPreviewPage>();
            services.AddScoped<CompoundStructurePage>();
            services.AddScoped<TreeSearchPage>();
            services.AddScoped<ChartCardPage>();
            services.AddScoped<ValueSummaryPage>();
            services.AddScoped<MemberCallPage>();

            services.AddScoped<MainWindowPage>();
            services.AddScoped<DeletionDialogPage>();
            services.AddScoped<SoftwareListPage>();

            return services;
        }
    }
}
