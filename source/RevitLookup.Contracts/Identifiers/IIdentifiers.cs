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
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Tools;

/// <summary>
///     Defines a contract that reads the modules and the identifiers of the API, finds the files with the settings of Revit, and runs the commands of an object.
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
    ///     Lists the identifiers of the Revit API without their labels.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the classes with their identifiers.
    /// </returns>
    /// <remarks>
    ///     The call doesn't wait for the Revit thread.
    ///     <see cref="ReadIdentifiersAsync" /> returns the labels and the values of each <c>ForgeTypeId</c>.
    /// </remarks>
    [JsonRpcMethod("tools/getIdentifiers")]
    Task<GetIdentifiersResult> GetIdentifiersAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the labels and the values of the identifiers of a class.
    /// </summary>
    /// <param name="request">The class.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the class with all its identifiers.
    /// </returns>
    [JsonRpcMethod("tools/readIdentifiers")]
    Task<IdentifierClass> ReadIdentifiersAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Finds the files that contain the settings of the running Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the paths.
    /// </returns>
    /// <remarks>The client reads and changes the files itself.</remarks>
    [JsonRpcMethod("tools/getConfiguration")]
    Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Runs a command of an object.
    /// </summary>
    /// <param name="request">The object and its command.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous run.
    ///     The task result contains the objects that the command returned.
    /// </returns>
    /// <remarks>
    ///     If the object has no such command or the command isn't available at this moment, the call fails with <see cref="Errors.NotFoundError" />.
    ///     If a person cancels the command in Revit, the call fails with <see cref="Errors.RevitRejectedError" />.
    /// </remarks>
    [JsonRpcMethod("tools/runAction")]
    Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken);
}
