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

using RevitLookup.Contracts.Errors;
using StreamJsonRpc;

namespace RevitLookup.Playground.Revit.Tests;

/// <summary>
///     Contains the assertions about the errors that a client receives.
/// </summary>
internal static class ContractAssertions
{
    /// <summary>
    ///     Asserts that the add-in rejects a request.
    /// </summary>
    /// <param name="request">The function that sends the request.</param>
    /// <returns>
    ///     A task that represents the asynchronous assertion.
    ///     The task result contains the error.
    /// </returns>
    public static async Task<ContractError> AssertRejectedAsync(Func<Task> request)
    {
        var exception = await Assert.That(request).Throws<RemoteInvocationException>();

        return (ContractError)exception!.DeserializedErrorData!;
    }
}
