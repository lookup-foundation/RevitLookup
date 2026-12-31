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

using Autodesk.Revit.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Actions;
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
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;
using RevitLookup.Editing;
using RevitLookup.Geometry.Rendering;
using RevitLookup.Inspection;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Members;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Paths;
using RevitLookup.Inspection.Previews;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Descriptors;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Samples;
using RevitLookup.Playground.Revit.Scripts;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Tools;
using RevitLookup.Scripts;
using RevitLookup.Selection;
using RevitLookup.Sessions;
using RevitLookup.Threading;

namespace RevitLookup.Playground.Revit;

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
        /// <remarks>The method replaces three services of <see cref="Backend.BackendRegistration" />: the tools with the modules of the emulated version, the reader of the objects with the delay of the members, and the entry points with the samples.</remarks>
        public IServiceCollection AddEmulatedRevit(int revitVersion, string productVersion)
        {
            services.AddSingleton(provider => new EmulatedRevit(revitVersion, provider.GetRequiredService<TimeProvider>()));
            services.AddSingleton<SampleSession>(static provider => provider.GetRequiredService<EmulatedRevit>().Session);
            services.AddSingleton<EmulatedSelection>();
            services.AddSingleton<EmulatedEvents>();
            services.AddSingleton<IRevitEventSenders>(static provider => provider.GetRequiredService<EmulatedEvents>());
            services.AddSingleton<IEventCallerFinder>(static provider => provider.GetRequiredService<EmulatedEvents>());

            services.AddSingleton(static provider => new UIControlledApplication(provider.GetRequiredService<SampleSession>()));
            services.AddSingleton(static provider => provider.GetRequiredService<UIControlledApplication>().ControlledApplication);
            services.AddSingleton<RevitThread>();
            services.AddSingleton<IRevitThread>(static provider => provider.GetRequiredService<RevitThread>());
            services.AddSingleton<RevitSession>();
            services.AddSingleton(provider => ActivatorUtilities.CreateInstance<EmulatedSession>(provider, productVersion));
            services.AddSingleton<ISession>(static provider => provider.GetRequiredService<EmulatedSession>());

            services.AddSingleton<RevitUnits>();
            services.AddSingleton<IRevitUnits<Document>>(static provider => provider.GetRequiredService<RevitUnits>());
            services.AddSingleton(new RevitIdentifiers(revitVersion));
            services.AddSingleton<IRevitIdentifiers>(static provider => provider.GetRequiredService<RevitIdentifiers>());
            services.AddSingleton<RunningRevit>();
            services.AddSingleton<IRevitRegistries, RevitRegistries>();
            services.AddSingleton<RevitEntryPoints<Document>>();
            services.AddSingleton<SampleEntryPoints>();
            services.Replace(ServiceDescriptor.Singleton<IRevitEntryPoints>(static provider => provider.GetRequiredService<SampleEntryPoints>()));
            services.AddSingleton<DocumentLinks>();
            services.AddSingleton<IRevitDocuments<Document>, RevitDocuments>();
            services.AddSingleton<RevitElements>();
            services.AddSingleton<IRevitElements<Document>>(static provider => provider.GetRequiredService<RevitElements>());
            services.AddHostedService(static provider => provider.GetRequiredService<RevitElements>());
            services.AddSingleton<IRevitObjects<Document>, RevitObjects>();
            services.AddSingleton<IRevitParameters, RevitParameters>();
            services.AddSingleton<IRevitValues, RevitValues>();
            services.AddSingleton<IRevitArguments<Document>, RevitArguments>();
            services.AddSingleton<IRevitPreviews<Document>, RevitPreviews>();
            services.AddSingleton<IRevitActions<Document>, EmulatedActions>();
            services.AddSingleton<IRevitTransactions<Document>, RevitTransactions>();
            services.AddSingleton(SampleDescriptors.Default);
            services.AddSingleton<WindowSelection>();
            services.AddSingleton<IRevitSelection<Document>>(static provider => provider.GetRequiredService<WindowSelection>());
            services.AddHostedService(static provider => provider.GetRequiredService<WindowSelection>());
            services.AddSingleton<IRevitViews<Document>, RevitViews>();
            services.Replace(ServiceDescriptor.Singleton(static provider => new ObjectComposer<Document>(provider.GetRequiredService<DescriptorMap>(), provider.GetRequiredService<SampleSession>().WaitForMember)));

            services.AddSingleton(_ => new RevitFolders(revitVersion));
            services.Replace(ServiceDescriptor.Scoped<ITools>(provider => ActivatorUtilities.CreateInstance<EmulatedTools>(provider, productVersion)));

            if (EmulatedSession.GetCapabilities(revitVersion).Contains(RevitCapability.Scripts))
            {
                services.AddSingleton<IScriptTransactions<Document>, ScriptTransactions>();
                services.AddScripts<Document>(new ScriptReferences($"{revitVersion}", typeof(EmulatedModel).Assembly));
            }

            return services;
        }
    }
}
