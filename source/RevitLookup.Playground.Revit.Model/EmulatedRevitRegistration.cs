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
using Microsoft.Extensions.DependencyInjection.Extensions;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Backend.Scripts;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Descriptors;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Events;
using RevitLookup.Playground.Revit.Model.Geometry.Rendering;
using RevitLookup.Playground.Revit.Model.Inspection;
using RevitLookup.Playground.Revit.Model.Modules;
using RevitLookup.Playground.Revit.Model.Samples;
using RevitLookup.Playground.Revit.Model.Scripts;
using RevitLookup.Playground.Revit.Model.Selection;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the emulated Revit.
/// </summary>
internal static class EmulatedRevitRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the emulated Revit to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="revitVersion">The year in the name of the version.</param>
        /// <param name="productVersion">The version of the installed RevitLookup.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>The method replaces three services of <see cref="Backend.BackendRegistration" />: the modules of the emulated version, the reader of the objects with the delay of the members, and the entry points with the samples.</remarks>
        public IServiceCollection AddEmulatedRevit(int revitVersion, string productVersion)
        {
            services.AddSingleton(provider => new EmulatedRevit(revitVersion, provider.GetRequiredService<TimeProvider>()));
            services.AddSingleton<SampleSession>(static provider => provider.GetRequiredService<EmulatedRevit>().Session);
            services.AddSingleton<EmulatedThread>();
            services.AddSingleton<IRevitThread>(static provider => provider.GetRequiredService<EmulatedThread>());

            services.AddSingleton(_ => new RevitFolders(revitVersion));
            services.AddSingleton(provider => ActivatorUtilities.CreateInstance<EmulatedSession>(provider, productVersion));
            services.AddSingleton<ISession>(static provider => provider.GetRequiredService<EmulatedSession>());
            services.AddHostedService(static provider => provider.GetRequiredService<EmulatedSession>());
            services.AddSingleton<EmulatedElements>();
            services.AddSingleton<IRevitElements<Document>>(static provider => provider.GetRequiredService<EmulatedElements>());
            services.AddHostedService(static provider => provider.GetRequiredService<EmulatedElements>());
            services.AddSingleton<EmulatedReferences>();
            services.AddSingleton<IRevitSelection<Document>>(static provider => provider.GetRequiredService<EmulatedReferences>());
            services.AddHostedService(static provider => provider.GetRequiredService<EmulatedReferences>());
            services.AddSingleton<EmulatedSelection>();
            services.AddHostedService(static provider => provider.GetRequiredService<EmulatedSelection>());
            services.AddSingleton<EmulatedEvents>();
            services.AddSingleton<IRevitEventSenders>(static provider => provider.GetRequiredService<EmulatedEvents>());
            services.AddSingleton<IEventCallerFinder>(static provider => provider.GetRequiredService<EmulatedEvents>());
            services.AddHostedService(static provider => provider.GetRequiredService<EmulatedEvents>());

            services.AddSingleton<IRevitUnits<Document>, EmulatedUnits>();
            services.AddSingleton<IRevitIdentifiers<Document>>(new EmulatedIdentifiers(revitVersion));
            services.AddSingleton<IRevitRegistries, EmulatedRegistries>();
            services.AddSingleton<RevitEntryPoints<Document>>();
            services.AddSingleton<SampleEntryPoints>();
            services.Replace(ServiceDescriptor.Singleton<IRevitEntryPoints>(static provider => provider.GetRequiredService<SampleEntryPoints>()));
            services.AddSingleton<IRevitDocuments<Document>, EmulatedDocuments>();
            services.AddSingleton<IRevitObjects<Document>, EmulatedObjects>();
            services.AddSingleton<IRevitParameters, EmulatedParameters>();
            services.AddSingleton<IRevitValues, EmulatedValues>();
            services.AddSingleton<IRevitArguments<Document>, EmulatedArguments>();
            services.AddSingleton<IRevitPreviews<Document>, EmulatedPreviews>();
            services.AddSingleton<IRevitActions<Document>, EmulatedActions>();
            services.AddSingleton<IRevitTransactions<Document>, EmulatedTransactions>();
            services.AddSingleton(SampleDescriptors.Default);
            services.AddSingleton<IRevitViews<Document>, EmulatedViews>();
            services.Replace(ServiceDescriptor.Singleton(static provider => new ObjectComposer<Document>(provider.GetRequiredService<DescriptorMap>(), provider.GetRequiredService<SampleSession>().WaitForMember)));

            services.Replace(ServiceDescriptor.Singleton<IModules>(provider => ActivatorUtilities.CreateInstance<EmulatedModules>(provider, productVersion)));

            if (EmulatedSession.GetCapabilities(revitVersion).Contains(RevitCapability.Scripts))
            {
                services.AddSingleton<IScriptTransactions<Document>, EmulatedScriptTransactions>();
                services.AddScripts<Document>(new ScriptReferences($"{revitVersion}", typeof(EmulatedModel).Assembly));
            }

            return services;
        }
    }
}
