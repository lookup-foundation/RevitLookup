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

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Sends requests to an emulated Revit without a connection between the processes.
/// </summary>
internal static class DirectRequest
{
    /// <summary>
    ///     Sends a request.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="send">The function that calls the emulated contract.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the response.
    /// </returns>
    /// <remarks>The caller continues before the request starts, as after a request to another process.</remarks>
    public static async Task<TResult> SendAsync<TResult>(Func<Task<TResult>> send)
    {
        await Task.Yield();

        return await send();
    }
}
