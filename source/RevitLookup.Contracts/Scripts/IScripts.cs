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

namespace RevitLookup.Contracts.Scripts;

/// <summary>
///     Defines a contract that runs scripts in Revit.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IScripts
{
    /// <summary>
    ///     Reads what the compilation of a script requires from this Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the framework, the assemblies, and the source of <c>Dump</c>.
    /// </returns>
    /// <remarks>The call doesn't wait for the Revit thread.</remarks>
    [JsonRpcMethod("scripts/getReferences")]
    Task<GetReferencesResult> GetReferencesAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Runs a compiled script on the Revit thread and returns its output during the run.
    /// </summary>
    /// <param name="request">The script and its arguments.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>The output in the order of the calls. The last item is <see cref="ExitOutput" />.</returns>
    /// <remarks>
    ///     <para>If the client doesn't request the next item, the script waits at its next output.</para>
    ///     <para>If the client ends the enumeration, the script fails at its next output or its next <see langword="await" />, and Revit undoes its changes.</para>
    /// </remarks>
    [JsonRpcMethod("scripts/run")]
    IAsyncEnumerable<ScriptOutput> RunAsync(RunScriptRequest request, CancellationToken cancellationToken);
}
