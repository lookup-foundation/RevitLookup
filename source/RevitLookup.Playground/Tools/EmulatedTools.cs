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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;
using RevitLookup.Playground.Editing;
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Model.Session;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Tools;

/// <summary>
///     Reads the modules and <c>Revit.ini</c> of the emulated Revit and runs the commands of its objects.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
internal sealed class EmulatedTools(EmulatedRevit revit, RequestQueue queue, OpenObjects objects) : ITools
{
    private IReadOnlyList<ConfigurationEntry> _configuration = RevitIni.Create(revit.Session.RevitVersion);

    /// <inheritdoc />
    public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult { Modules = RevitModules.Create(revit.Session.RevitVersion) });
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new RevitConfiguration { Path = RevitIni.GetPath(revit.Session.RevitVersion), Entries = _configuration });
    }

    /// <inheritdoc />
    /// <remarks>The next request reads the entries from the memory of the playground.</remarks>
    public Task WriteConfigurationAsync(WriteConfigurationRequest request, CancellationToken cancellationToken)
    {
        _configuration = request.Entries;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var openObject = objects.Get(request.ObjectId, revit.Session.Document);
            if (openObject.Item.Actions.All(action => action.Id != request.ActionId))
            {
                throw new ContractException(new NotFoundError { MissingPart = request.ActionId });
            }

            return new RunActionResult { ObjectIds = Run(openObject, request.ActionId).ToArray() };
        }, cancellationToken);
    }

    private IEnumerable<string> Run(OpenObject openObject, string actionId)
    {
        switch (actionId)
        {
            case SampleElement.DeleteActionId when openObject.Item is SampleElement element:
                EmulatedEditing.Delete(revit, [element]);

                return [];
            case SampleCommands.PostActionId:
                revit.IsCommandActive = true;

                return [];
            default:
                var document = revit.Session.Document ?? throw new ContractException(new DocumentClosedError());

                return SamplePerformanceRules.Check(openObject.Item.Name, document.GetElements).Select(message => objects.Open(message).Id);
        }
    }
}
