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
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the inspector of objects.
/// </summary>
internal static class InspectorRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the members, the items, the path, and the details of the open object to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>Each section of a window has its own open object. The pinned members and the visibility of the details are the same in all windows. The next window has the last filter and order of the members and the last layout of the sets.</remarks>
        public IServiceCollection AddInspector()
        {
            services.AddSettingsFile("PinnedMembers.json", SettingsJsonContext.Default.PinnedMembers);
            services.AddSettingsFile(MemberListSettings.FileName, SettingsJsonContext.Default.MemberListSettings);
            services.AddSettingsFile("Comparison.json", SettingsJsonContext.Default.ComparisonSettings);
            services.AddSettingsFile("Details.json", SettingsJsonContext.Default.DetailsSettings);
            services.AddSingleton<MemberTimes>();
            services.AddTransient<InspectorViewModel>();
            services.AddTransient<InspectorStepFactory>();
            services.AddTransient<DetailsViewModel>();
            services.AddTransient<ObjectReader>();
            services.AddTransient<MemberWriter>();
            services.AddTransient<ObjectCommands>();

            return services;
        }
    }
}
