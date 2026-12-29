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

namespace RevitLookup.Cli.Model;

/// <summary>
///     Writes the message about a command that failed.
/// </summary>
internal static class ErrorMessage
{
    /// <summary>
    ///     Creates the message for an exception.
    /// </summary>
    /// <param name="exception">The exception of the command.</param>
    /// <param name="style">The names of the commands.</param>
    /// <returns>The cause and the next action.</returns>
    public static string Create(Exception exception, ResponseStyle style)
    {
        return exception switch
        {
            RemoteInvocationException { DeserializedErrorData: NotFoundError missing } => $"'{missing.MissingPart}' is not found. List the elements with {style.Find} and the members of an element with {style.Get}.",
            RemoteInvocationException { DeserializedErrorData: DocumentClosedError } => "The document is closed. Open it in Revit and repeat the command.",
            RemoteInvocationException { DeserializedErrorData: ObjectDeletedError } => $"The element is deleted. Find the current elements with {style.Find}.",
            RemoteInvocationException { DeserializedErrorData: ProtocolMismatchError mismatch } => $"The add-in {mismatch.ProductVersion} uses version {mismatch.ProtocolVersion} of the protocol. Update RevitLookup for each version of Revit and restart Revit.",
            RemoteMethodNotFoundException => "The add-in in this Revit has no such command. Update RevitLookup and restart Revit.",
            ConnectionLostException or IOException or ObjectDisposedException => "Revit closed the connection. Open Revit and repeat the command.",
            _ => exception.Message
        };
    }
}
