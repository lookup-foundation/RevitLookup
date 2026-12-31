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
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Descriptors;
using RevitLookup.Editing;
using RevitLookup.Events;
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
using RevitLookup.Selection;
using RevitLookup.Sessions;
using RevitLookup.Threading;
using RevitLookup.Tools;
#if REVIT2025_OR_GREATER
using RevitLookup.Backend.Scripts;
using RevitLookup.Scripts;
#endif

namespace RevitLookup;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add this Revit.
/// </summary>
internal static class RevitRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the services that call the Revit API to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="application">The application that starts the add-in.</param>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>Only the Revit thread calls the method and starts the host, because the services subscribe to the events of Revit.</remarks>
        public IServiceCollection AddRevit(UIControlledApplication application)
        {
            services.AddSingleton(application);
            services.AddSingleton(application.ControlledApplication);
            services.AddSingleton(application.ControlledApplication.FindConfiguration());
            services.AddSingleton(new RevitThread(application.MainWindowHandle));
            services.AddSingleton<IRevitThread>(static provider => provider.GetRequiredService<RevitThread>());
            services.AddSingleton<RevitSession>();
            services.AddSingleton<ISession>(static provider => provider.GetRequiredService<RevitSession>());
            services.AddHostedService(static provider => provider.GetRequiredService<RevitSession>());

            services.AddSingleton<RevitUnits>();
            services.AddSingleton<IRevitUnits<Document>>(static provider => provider.GetRequiredService<RevitUnits>());
            services.AddSingleton<RevitIdentifiers>();
            services.AddSingleton<IRevitIdentifiers>(static provider => provider.GetRequiredService<RevitIdentifiers>());
            services.AddSingleton<RunningRevit>();
            services.AddSingleton<IRevitRegistries, RevitRegistries>();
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
            services.AddSingleton<IRevitActions<Document>, RevitActions>();
            services.AddSingleton<IRevitTransactions<Document>, RevitTransactions>();
            services.AddSingleton(AddinDescriptors.Default);

            services.AddSingleton<WindowSelection>();
            services.AddSingleton<IRevitSelection<Document>>(static provider => provider.GetRequiredService<WindowSelection>());
            services.AddHostedService(static provider => provider.GetRequiredService<WindowSelection>());
            services.AddSingleton<IRevitViews<Document>, RevitViews>();

            services.AddSingleton<IRevitEventSenders, RevitEventSenders>();
            services.AddSingleton<IEventCallerFinder>(new AddinCallFinder(typeof(Document).Assembly));

#if REVIT2025_OR_GREATER
            services.AddSingleton<IScriptTransactions<Document>, ScriptTransactions>();
            services.AddScripts<Document>(new ScriptReferences(application.ControlledApplication.VersionNumber, typeof(Document).Assembly, typeof(UIApplication).Assembly));

#endif
            return services;
        }
    }
}
