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

using RevitLookup.Backend.Inspection.Identifiers;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tools;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Backend.Tools;

/// <summary>
///     Represents the assemblies, the identifiers, and the files with the settings of this Revit.
/// </summary>
/// <param name="configuration">The paths of the files.</param>
/// <param name="queue">The queue of the Revit thread.</param>
/// <param name="identifiers">The identifiers of the API.</param>
/// <remarks>The thread that receives a request reads the assemblies and the names of the identifiers. An open dialog of Revit delays only the labels.</remarks>
internal sealed class RevitTools(RevitConfiguration configuration, RevitQueue queue, IRevitIdentifiers identifiers) : ITools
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

        return queue.RunAsync(ReadIdentifiers(identifierClass), cancellationToken);
    }

    /// <inheritdoc />
    public Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(configuration);
    }

    // TODO: Run the commands of the objects
    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        throw new LocalRpcException("The add-in can't run a command of an object.") { ErrorCode = (int)JsonRpcErrorCode.MethodNotFound };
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
}
