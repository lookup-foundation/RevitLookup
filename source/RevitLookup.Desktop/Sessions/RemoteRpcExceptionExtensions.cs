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

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Contains extension members for <see cref="RemoteRpcException" />.
/// </summary>
internal static class RemoteRpcExceptionExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="RemoteRpcException" />.
    /// </summary>
    /// <param name="exception">The error of a request.</param>
    extension(RemoteRpcException exception)
    {
        /// <summary>
        ///     Gets the message that the window shows about a failed command.
        /// </summary>
        public string UserMessage => exception.DeserializedErrorData switch
        {
            RevitRejectedError error => string.Join(Environment.NewLine, error.Messages),
            ObjectDeletedError => "The element is deleted.",
            DocumentClosedError => "The document of the object is closed.",
            NotFoundError => "Select the object again.",
            _ => exception.Message
        };

        /// <summary>
        ///     Gets the message that the window shows if Revit can't select or show an object.
        /// </summary>
        public string SelectionMessage => exception.DeserializedErrorData is NotFoundError ? "Revit selects and shows only the objects that a view contains." : exception.UserMessage;

        /// <summary>
        ///     Gets the message that the window shows about a failed request for a member or a command of an object.
        /// </summary>
        /// <param name="name">The name of the member or the command.</param>
        /// <returns>The message, which contains the name if the object doesn't have this member or command.</returns>
        public string GetPartMessage(string name)
        {
            return exception.DeserializedErrorData is NotFoundError ? $"\"{name}\" is not available. Select the object again." : exception.UserMessage;
        }
    }
}
