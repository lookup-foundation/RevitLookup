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

using PolyType;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Tools;

/// <summary>
///     Defines a contract that reads the modules and <c>Revit.ini</c> and runs the commands of an object.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ITools
{
    /// <summary>
    ///     Reads the assemblies that the Revit process loaded.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the assemblies.
    /// </returns>
    [JsonRpcMethod("tools/getModules")]
    Task<GetModulesResult> GetModulesAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the entries of <c>Revit.ini</c>.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the entries.
    /// </returns>
    [JsonRpcMethod("tools/getConfiguration")]
    Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Replaces the entries of <c>Revit.ini</c>.
    /// </summary>
    /// <param name="request">The entries.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    /// <remarks>Revit reads the file when it starts.</remarks>
    [JsonRpcMethod("tools/writeConfiguration")]
    Task WriteConfigurationAsync(WriteConfigurationRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Runs a command of an object.
    /// </summary>
    /// <param name="request">The object and its command.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous run.
    ///     The task result contains the objects that the command returned.
    /// </returns>
    [JsonRpcMethod("tools/runAction")]
    Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken);
}
