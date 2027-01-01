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

namespace RevitLookup.Contracts.Identifiers;

/// <summary>
///     Defines a contract that reads the identifiers of the Revit API.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IIdentifiers
{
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
    ///     <see cref="ReadAsync" /> returns the labels and the values of each <c>ForgeTypeId</c>.
    /// </remarks>
    [JsonRpcMethod("identifiers/getClasses")]
    Task<GetIdentifierClassesResult> GetClassesAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the labels and the values of the identifiers of a class.
    /// </summary>
    /// <param name="request">The class.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the class with all its identifiers.
    /// </returns>
    [JsonRpcMethod("identifiers/read")]
    Task<IdentifierClass> ReadAsync(ReadIdentifiersRequest request, CancellationToken cancellationToken);
}
