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
using StreamJsonRpc;

namespace RevitLookup.Contracts.Errors;

/// <summary>
///     The exception that is thrown when an implementation of a contract rejects a request.
/// </summary>
/// <remarks>The client receives a <see cref="RemoteInvocationException" /> with the same error.</remarks>
public sealed class ContractException : LocalRpcException
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ContractException" /> class.
    /// </summary>
    /// <param name="error">The cause of the failure.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error" /> is <see langword="null" />.</exception>
    public ContractException(ContractError error) : base(GetMessage(error))
    {
        Error = error;
        ErrorCode = (int)GetCode(error);
        ErrorData = error;
    }

    /// <summary>
    ///     Gets the cause of the failure.
    /// </summary>
    public ContractError Error { get; }

    /// <summary>
    ///     Returns the type of the data that a response with the code contains.
    /// </summary>
    /// <param name="code">The code of the response.</param>
    /// <returns>The type of the error, or <see langword="null" /> if the contracts don't define the code.</returns>
    internal static Type? FindErrorType(int code)
    {
        return (ContractErrorCode)code switch
        {
            ContractErrorCode.ProtocolMismatch => typeof(ProtocolMismatchError),
            ContractErrorCode.RequestTimeout => typeof(RequestTimeoutError),
            ContractErrorCode.ObjectDeleted => typeof(ObjectDeletedError),
            ContractErrorCode.DocumentClosed => typeof(DocumentClosedError),
            ContractErrorCode.NotFound => typeof(NotFoundError),
            ContractErrorCode.RevitRejected => typeof(RevitRejectedError),
            ContractErrorCode.InvalidArgument => typeof(InvalidArgumentError),
            _ => null
        };
    }

    private static ContractErrorCode GetCode(ContractError error)
    {
        return error switch
        {
            ProtocolMismatchError => ContractErrorCode.ProtocolMismatch,
            RequestTimeoutError => ContractErrorCode.RequestTimeout,
            ObjectDeletedError => ContractErrorCode.ObjectDeleted,
            DocumentClosedError => ContractErrorCode.DocumentClosed,
            NotFoundError => ContractErrorCode.NotFound,
            RevitRejectedError => ContractErrorCode.RevitRejected,
            InvalidArgumentError => ContractErrorCode.InvalidArgument
        };
    }

    private static string GetMessage(ContractError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return error switch
        {
            ProtocolMismatchError mismatch => $"The add-in {mismatch.ProductVersion} uses version {mismatch.ProtocolVersion} of the protocol. Restart Revit to finish the update.",
            RequestTimeoutError { WaitReason: WaitReason.DialogOpen } => "Revit did not process the request within its time limit. Close the open dialog and repeat the request.",
            RequestTimeoutError { WaitReason: WaitReason.CommandActive } => "Revit did not process the request within its time limit. Finish the active command and repeat the request.",
            RequestTimeoutError { WaitReason: WaitReason.ScriptActive } => "Revit did not process the request within its time limit. Wait for the end of the script and repeat the request.",
            RequestTimeoutError => "Revit did not process the request within its time limit. Repeat the request.",
            ObjectDeletedError => "The model does not contain the element.",
            DocumentClosedError => "The document of the object is closed.",
            NotFoundError missing => $"'{missing.MissingPart}' is not found.",
            RevitRejectedError rejection => $"Revit rolled back the transaction: {string.Join(" ", rejection.Messages)}",
            InvalidArgumentError invalid => $"The argument '{invalid.ParameterName}' is invalid. {invalid.Message}"
        };
    }
}
