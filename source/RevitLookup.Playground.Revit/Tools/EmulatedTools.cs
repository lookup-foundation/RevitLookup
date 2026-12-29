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
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Selection;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Tools;

/// <summary>
///     Represents the modules, the identifiers, the files with the settings, and the commands of the emulated Revit.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
/// <param name="reader">The reader of the objects.</param>
/// <param name="selection">The selection in Revit.</param>
/// <param name="folders">The folders with the settings.</param>
/// <param name="productVersion">The installed version of RevitLookup.</param>
internal sealed class EmulatedTools(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader, EmulatedSelection selection, RevitFolders folders, string productVersion) : ITools
{
    /// <inheritdoc />
    public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult { Modules = RevitModules.Create(revit.Session.RevitVersion, productVersion) });
    }

    /// <inheritdoc />
    public Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetIdentifiersResult { Classes = revit.Session.Identifiers.Names });
    }

    /// <inheritdoc />
    public async Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        var identifierClass = revit.Session.Identifiers.Classes.FirstOrDefault(identifierClass => identifierClass.Name == request.Class) ?? throw new ContractException(new NotFoundError { MissingPart = request.Class });

        return await queue.RunAsync(() => identifierClass, cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(folders.GetConfiguration());
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var openObject = objects.Get(request.ObjectId);
            if (reader.Describe(openObject).Actions.All(action => action.Id != request.ActionId))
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
            case ObjectReader.SelectActionId or ObjectReader.ShowActionId:
                selection.SelectObjects([openObject]);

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
