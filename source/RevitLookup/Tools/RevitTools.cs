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

using RevitLookup.Contracts.Tools;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Tools;

/// <summary>
///     Represents the assemblies and the files with the settings of this Revit.
/// </summary>
/// <param name="configuration">The paths of the files.</param>
/// <remarks>The thread that receives a request reads the assemblies. An open dialog of Revit doesn't delay the response.</remarks>
internal sealed class RevitTools(RevitConfiguration configuration) : ITools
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
}
