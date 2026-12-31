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

using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Backend.Tools;

/// <summary>
///     Represents the assemblies, the identifiers, and the files with the settings of this Revit, and the commands of its objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="actions">The commands of the objects.</param>
/// <param name="identifiers">The identifiers of the API.</param>
/// <param name="configuration">The paths of the files.</param>
/// <remarks>The thread that receives a request reads the assemblies and the names of the identifiers. An open dialog of Revit delays only the labels and the commands.</remarks>
internal sealed class RevitTools<TDocument>(OpenObjects<TDocument> objects, IRevitActions<TDocument> actions, IRevitIdentifiers identifiers, RevitConfiguration configuration) : ITools where TDocument : class
{
    /// <inheritdoc />
    public Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetModulesResult
        {
            Modules = [..AppDomain.CurrentDomain.GetAssemblies().Select(static assembly => assembly.ToContract())]
        });
    }

    /// <inheritdoc />
    public Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetIdentifiersResult { Classes = identifiers.Classes });
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">The API has no such class of identifiers.</exception>
    public Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken)
    {
        var identifierClass = identifiers.Classes.FirstOrDefault(identifierClass => identifierClass.Name == request.Class) ?? throw new ContractException(new NotFoundError { MissingPart = request.Class });

        return objects.RunAsync(_ => ReadIdentifiers(identifierClass), cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(configuration);
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">The object is deleted, the command isn't available, or a person canceled it.</exception>
    /// <remarks>The step with the command also creates the response. A client repeats a request after a timeout, and a command of Revit that starts between two steps would run twice.</remarks>
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([request.ObjectId], batch => RunAction(request, batch), cancellationToken);
    }

    private IEnumerable<IdentifierClass?> ReadIdentifiers(IdentifierClass identifierClass)
    {
        var readIdentifiers = new List<ApiIdentifier>(identifierClass.Identifiers.Count);

        foreach (var identifier in identifierClass.Identifiers)
        {
            readIdentifiers.Add(identifiers.Read(identifierClass.Name, identifier));

            yield return null;
        }

        yield return identifierClass with { Identifiers = readIdentifiers };
    }

    private IEnumerable<RunActionResult?> RunAction(RunActionRequest request, ObjectBatch<TDocument> batch)
    {
        var source = objects.Registry.Resolve(request.ObjectId);
        var results = RunAction(request.ActionId, source);

        yield return new RunActionResult { ObjectIds = [..results.Select(result => batch.Add(new InspectedSource<TDocument>(result, source.Document, source.Path)))] };
    }

    private IReadOnlyList<object> RunAction(string actionId, InspectedSource<TDocument> source)
    {
        try
        {
            return actions.RunAction(actionId, source.Value, source.Document) ?? throw new ContractException(new NotFoundError { MissingPart = actionId });
        }
        catch (OperationCanceledException)
        {
            throw new ContractException(new RevitRejectedError { Messages = ["The command is canceled in Revit."] });
        }
    }
}
