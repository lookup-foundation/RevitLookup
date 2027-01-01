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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Defines a contract that opens objects, reads their members, and runs their commands.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IInspection
{
    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    /// <param name="request">The path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous open operation.
    ///     The task result contains the description of the object.
    /// </returns>
    [JsonRpcMethod("inspection/open")]
    Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the descriptions of open objects.
    /// </summary>
    /// <param name="request">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the descriptions in the order of the request.
    /// </returns>
    [JsonRpcMethod("inspection/describe")]
    Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the identifiers of all elements of a collection.
    /// </summary>
    /// <param name="request">The identifier of the collection.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the identifiers in the order of the collection.
    /// </returns>
    [JsonRpcMethod("inspection/getItems")]
    Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the names and the declared types of the members of an object.
    /// </summary>
    /// <param name="request">The object and the filter of its members.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the members without their values.
    /// </returns>
    /// <remarks>
    ///     <para>The call doesn't wait for the Revit thread.</para>
    ///     <para>After <see cref="OpenAsync" />, <see cref="GetItemsAsync" />, or a <see cref="DescribeAsync" /> that requests only this object, the result also contains the parameters of an element or of a collection with the parameters of one element.</para>
    /// </remarks>
    [JsonRpcMethod("inspection/getMembers")]
    Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the values of the members of one or several objects.
    /// </summary>
    /// <param name="request">The objects, the members, and the limits of the response.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the members of each object.
    /// </returns>
    /// <remarks>
    ///     A member that the time limit excludes has the state <see cref="MemberState.Pending" />.
    ///     The client requests it again.
    /// </remarks>
    [JsonRpcMethod("inspection/readMembers")]
    Task<ReadMembersResult> ReadMembersAsync(ReadMembersRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Calls one member.
    /// </summary>
    /// <param name="request">The member and its arguments.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous call.
    ///     The task result contains the member with its new value.
    /// </returns>
    /// <remarks>If the text of an argument doesn't describe a value of its parameter, the call fails with <see cref="Errors.InvalidArgumentError" />.</remarks>
    [JsonRpcMethod("inspection/evaluate")]
    Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the data of the drawing that <see cref="InspectedObject.PreviewKind" /> names.
    /// </summary>
    /// <param name="request">The identifier of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the data of the drawing.
    /// </returns>
    [JsonRpcMethod("inspection/getPreview")]
    Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Converts a number without a unit to the quantities that it can mean.
    /// </summary>
    /// <param name="request">The number and the units of the quantities.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous conversion.
    ///     The task result contains a length, an area, a volume, and an angle.
    /// </returns>
    [JsonRpcMethod("inspection/convert")]
    Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken);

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
    [JsonRpcMethod("inspection/runAction")]
    Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Releases objects that the client doesn't show.
    /// </summary>
    /// <param name="request">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous release operation.</returns>
    /// <remarks>The identifier of a released object isn't valid.</remarks>
    [JsonRpcMethod("inspection/release")]
    Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken);
}
