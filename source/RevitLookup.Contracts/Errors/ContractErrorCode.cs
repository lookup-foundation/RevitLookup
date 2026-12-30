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

namespace RevitLookup.Contracts.Errors;

/// <summary>
///     Determines the <c>code</c> of an error in a JSON-RPC response.
/// </summary>
/// <remarks>JSON-RPC reserves the numbers from -32768 to -32000.</remarks>
internal enum ContractErrorCode
{
    /// <summary>
    ///     The data is <see cref="ProtocolMismatchError" />.
    /// </summary>
    ProtocolMismatch = 1000,

    /// <summary>
    ///     The data is <see cref="RequestTimeoutError" />.
    /// </summary>
    RequestTimeout = 1001,

    /// <summary>
    ///     The data is <see cref="ObjectDeletedError" />.
    /// </summary>
    ObjectDeleted = 1002,

    /// <summary>
    ///     The data is <see cref="DocumentClosedError" />.
    /// </summary>
    DocumentClosed = 1003,

    /// <summary>
    ///     The data is <see cref="NotFoundError" />.
    /// </summary>
    NotFound = 1004,

    /// <summary>
    ///     The data is <see cref="RevitRejectedError" />.
    /// </summary>
    RevitRejected = 1005,

    /// <summary>
    ///     The data is <see cref="InvalidArgumentError" />.
    /// </summary>
    InvalidArgument = 1006
}
