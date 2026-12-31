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

using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Contracts.Errors;

/// <summary>
///     Represents the cause of a failed request.
/// </summary>
/// <remarks>The client receives the error in <see cref="StreamJsonRpc.RemoteRpcException.DeserializedErrorData" />.</remarks>
public closed record ContractError;

/// <summary>
///     Represents a connection between two processes with different major versions of the protocol.
/// </summary>
public sealed record ProtocolMismatchError : ContractError
{
    /// <summary>
    ///     Gets or initializes the major and the minor version of the protocol in the add-in.
    /// </summary>
    public required string ProtocolVersion { get; init; }

    /// <summary>
    ///     Gets or initializes the version of the add-in.
    /// </summary>
    public required string ProductVersion { get; init; }
}

/// <summary>
///     Represents a request that waited for the Revit thread longer than its time limit.
/// </summary>
public sealed record RequestTimeoutError : ContractError
{
    /// <summary>
    ///     Gets or initializes what blocks the queue of the Revit thread.
    /// </summary>
    public required WaitReason WaitReason { get; init; }
}

/// <summary>
///     Represents a request for an element that the model doesn't contain.
/// </summary>
public sealed record ObjectDeletedError : ContractError
{
    /// <summary>
    ///     Gets or initializes the identifiers of all deleted objects of the request.
    /// </summary>
    /// <remarks>The list is empty if the request selects the object by a path.</remarks>
    public required IReadOnlyList<string> ObjectIds { get; init; }
}

/// <summary>
///     Represents a request for an object of a closed document.
/// </summary>
public sealed record DocumentClosedError : ContractError;

/// <summary>
///     Represents a request with a wrong path or a wrong identifier.
/// </summary>
public sealed record NotFoundError : ContractError
{
    /// <summary>
    ///     Gets or initializes the identifier, or the first part of the path that has no object.
    /// </summary>
    public required string MissingPart { get; init; }
}

/// <summary>
///     Represents a transaction that Revit rolled back.
/// </summary>
/// <remarks>A command of an object that a person canceled in Revit has the same error.</remarks>
public sealed record RevitRejectedError : ContractError
{
    /// <summary>
    ///     Gets or initializes the messages of Revit.
    /// </summary>
    public required IReadOnlyList<string> Messages { get; init; }
}

/// <summary>
///     Represents a call of a method whose argument has a wrong text.
/// </summary>
public sealed record InvalidArgumentError : ContractError
{
    /// <summary>
    ///     Gets or initializes the <see cref="Inspection.Members.MemberParameter.Name" /> of the first parameter with a wrong argument.
    /// </summary>
    public required string ParameterName { get; init; }

    /// <summary>
    ///     Gets or initializes the message that states the correct text.
    /// </summary>
    public required string Message { get; init; }
}
