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
using RevitLookup.Backend.Connections;
using RevitLookup.Backend.Desktop;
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
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Backend.Modules;
using RevitLookup.Backend.Search;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Threading;
using RevitLookup.Backend.Tree;
using RevitLookup.Backend.Tree.Search;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend;

/// <summary>
///     Contains extension members for <see cref="IServiceCollection" /> to add the implementations of the contracts.
/// </summary>
internal static class BackendRegistration
{
    /// <summary>
    ///     Defines extensions for <see cref="IServiceCollection" />.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the implementations of the contracts to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <typeparam name="TDocument">The type of a document.</typeparam>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <remarks>
        ///     <para>The host registers the interfaces that call Revit, the descriptors of the types, the session, the window process, the update, and the logging.</para>
        ///     <para>All connections share a singleton, and each connection has its own scoped services. <see cref="AddinContractsFactory{TDocument}" /> creates the scope.</para>
        /// </remarks>
        public IServiceCollection AddBackend<TDocument>() where TDocument : class
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<RevitQueue>();
            services.AddSingleton<ObjectPicker<TDocument>>();
            services.AddSingleton<WindowLauncher<TDocument>>();
            services.AddSingleton<AddinContractsFactory<TDocument>>();

            services.AddSingleton<ObjectPaths<TDocument>>();
            services.AddSingleton<ObjectComposer<TDocument>>();
            services.AddSingleton<ValueConverter<TDocument>>();
            services.AddSingleton<ElementParameters<TDocument>>();
            services.AddSingleton<ArgumentParser<TDocument>>();
            services.AddSingleton<PreviewReader<TDocument>>();
            services.AddSingleton<ObjectActions<TDocument>>();
            services.AddSingleton<IRevitEntryPoints, RevitEntryPoints<TDocument>>();

            services.AddScoped<ObjectRegistry<TDocument>>();
            services.AddScoped(static provider => new MemberCatalog(provider.GetRequiredService<ArgumentParser<TDocument>>().GetKind));
            services.AddScoped<OpenObjects<TDocument>>();
            services.AddScoped<ObjectFinder<TDocument>>();
            services.AddScoped<ObjectDescriber<TDocument>>();
            services.AddScoped<MemberReader<TDocument>>();
            services.AddScoped<MemberInvoker<TDocument>>();
            services.AddScoped<MemberAssignmentParser<TDocument>>();

            services.AddScoped<TreeRowFactory<TDocument>>();
            services.AddScoped<BranchFinder<TDocument>>();
            services.AddScoped<TreeFinder<TDocument>>();
            services.AddScoped<TreeSearch<TDocument>>();

            services.AddScoped<WindowSession<TDocument>>();
            services.AddScoped<ITree, TreeService<TDocument>>();
            services.AddScoped<IInspection, InspectionService<TDocument>>();
            services.AddScoped<ISearch, SearchService<TDocument>>();
            services.AddScoped<ISelection, SelectionService<TDocument>>();
            services.AddScoped<IGeometry, GeometryService<TDocument>>();
            services.AddScoped<IEditing, EditingService<TDocument>>();
            services.AddScoped<IEvents, EventService<TDocument>>();
            services.AddSingleton<IModules, ModuleService>();
            services.AddScoped<IIdentifiers, IdentifierService<TDocument>>();

            return services;
        }
    }
}
