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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Backend.Tools;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;
using RevitLookup.Descriptors;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Tools;

/// <summary>
///     Represents the modules, the identifiers, the files with the settings, and the commands of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
/// <param name="identifiers">The identifiers of the Revit API.</param>
/// <param name="folders">The folders with the settings.</param>
/// <param name="productVersion">The installed version of RevitLookup.</param>
internal sealed class EmulatedTools(EmulatedRevit revit, RevitQueue queue, OpenObjects<Document> objects, RevitIdentifiers identifiers, RevitFolders folders, string productVersion) : ITools
{
    // The configuration creates its files at the first request
    private RevitTools Tools => field ??= new RevitTools(folders.GetConfiguration(), queue, identifiers);

    /// <inheritdoc />
    public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult { Modules = RevitModules.Create(revit.Session.RevitVersion, productVersion) });
    }

    /// <inheritdoc />
    public Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken)
    {
        return Tools.GetIdentifiersAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        return Tools.ReadIdentifiersAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Tools.GetConfigurationAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var source = objects.Registry.Resolve(request.ObjectId);
            var action = AddinActions.Default.GetActions(source.Value).FirstOrDefault(action => action.Id == request.ActionId && action.CanExecute(source.Value, source.Document));

            if (action is null)
            {
                throw new ContractException(new NotFoundError { MissingPart = request.ActionId });
            }

            return new RunActionResult { ObjectIds = [.. action.Execute(source.Value, source.Document).Select(value => objects.Registry.Add(new InspectedSource<Document>(value, source.Document, source.Path)))] };
        }, cancellationToken);
    }
}
