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

using StreamJsonRpc;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Contains extension members for <see cref="Exception" />.
/// </summary>
internal static class ExceptionExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Exception" />.
    /// </summary>
    /// <param name="exception">The exception of a request.</param>
    extension(Exception exception)
    {
        /// <summary>
        ///     Gets a value indicating whether the request failed because Revit or the window closed the connection.
        /// </summary>
        /// <remarks>
        ///     The window closes together with the connection, therefore it shows no message.
        ///     The value is <see langword="false" /> for an error of the add-in.
        /// </remarks>
        public bool IsConnectionClosed => exception is ConnectionLostException or IOException or ObjectDisposedException;
    }
}
