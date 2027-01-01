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
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Backend.Inspection.Values;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the model of a fake Revit.
/// </summary>
internal static class FakeRevitRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the documents with their objects to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="model">The documents, the objects, the parameters, and the transactions.</param>
        /// <param name="elements">The elements of the documents.</param>
        /// <param name="identifiers">The identifiers of the API.</param>
        /// <param name="descriptors">The descriptors of the types.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        public IServiceCollection AddFakeRevit(FakeRevitModel model, FakeRevitElements elements, FakeRevitIdentifiers identifiers, DescriptorMap descriptors)
        {
            services.AddSingleton(descriptors);
            services.AddSingleton<IRevitDocuments<SampleDocument>>(model);
            services.AddSingleton<IRevitElements<SampleDocument>>(elements);
            services.AddSingleton<IRevitIdentifiers<SampleDocument>>(identifiers);
            services.AddSingleton<IRevitObjects<SampleDocument>>(model);
            services.AddSingleton<IRevitParameters>(new FakeRevitParameters(model));
            services.AddSingleton<IRevitValues>(model);
            services.AddSingleton<IRevitUnits<SampleDocument>, FakeRevitUnits>();
            services.AddSingleton<IRevitArguments<SampleDocument>>(model);
            services.AddSingleton<IRevitPreviews<SampleDocument>>(model);
            services.AddSingleton<IRevitTransactions<SampleDocument>>(model);
            services.AddSingleton<IRevitRegistries, FakeRevitRegistries>();

            return services;
        }
    }
}
