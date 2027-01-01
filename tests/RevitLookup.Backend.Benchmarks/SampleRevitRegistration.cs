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

using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;

namespace RevitLookup.Backend.Benchmarks;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add a Revit with one document.
/// </summary>
internal static class SampleRevitRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds a Revit that runs each portion immediately to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="document">The open document.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddSampleRevit(SampleDocument document)
        {
            var model = new SampleModel(document);

            services.AddSingleton(document);
            services.AddSingleton<IRevitThread, ImmediateRevitThread>();
            services.AddSingleton(DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder().Add<SampleObject>(static _ => new SampleObjectDescriptor()).Build()));
            services.AddSingleton<IRevitDocuments<SampleDocument>>(model);
            services.AddSingleton<IRevitObjects<SampleDocument>>(model);
            services.AddSingleton<IRevitIdentifiers<SampleDocument>>(model);
            services.AddSingleton<IRevitParameters, SampleParameters>();
            services.AddSingleton<IRevitValues>(model);
            services.AddSingleton<IRevitUnits<SampleDocument>>(model);
            services.AddSingleton<IRevitArguments<SampleDocument>>(model);
            services.AddSingleton<IRevitPreviews<SampleDocument>>(model);
            services.AddSingleton<IRevitActions<SampleDocument>>(model);
            services.AddSingleton<IRevitTransactions<SampleDocument>>(model);
            services.AddSingleton<IRevitElements<SampleDocument>, SampleElements>();
            services.AddSingleton<IRevitRegistries, SampleRegistries>();
            services.AddSingleton<IRevitSelection<SampleDocument>, SampleSelection>();

            return services;
        }
    }
}
