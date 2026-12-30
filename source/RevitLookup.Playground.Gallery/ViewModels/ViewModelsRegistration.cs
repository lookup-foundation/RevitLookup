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
using RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;
using RevitLookup.Playground.Gallery.ViewModels.Pages.Windows;

namespace RevitLookup.Playground.Gallery.ViewModels;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the view models of the pages.
/// </summary>
internal static class ViewModelsRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the view models of the pages to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddGalleryViewModels()
        {
            services.AddScoped<SectionLayoutPageViewModel>();
            services.AddScoped<FactsPageViewModel>();
            services.AddScoped<ValuesPageViewModel>();
            services.AddScoped<ValueEditorPageViewModel>();
            services.AddScoped<ReleaseNotesPageViewModel>();
            services.AddScoped<ThemePreviewPageViewModel>();
            services.AddScoped<GeometryPreviewPageViewModel>();
            services.AddScoped<CompoundStructurePageViewModel>();
            services.AddScoped<TreeSearchPageViewModel>();
            services.AddScoped<ChartCardPageViewModel>();
            services.AddScoped<ValueSummaryPageViewModel>();
            services.AddScoped<MemberCallPageViewModel>();

            services.AddScoped<MainWindowPageViewModel>();
            services.AddScoped<DeletionDialogPageViewModel>();
            services.AddScoped<SoftwareListPageViewModel>();

            return services;
        }
    }
}
