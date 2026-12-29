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

namespace RevitLookup.Backend.Desktop;

/// <summary>
///     Defines a contract that starts the window process for the commands of a person.
/// </summary>
internal interface IWindowProcess
{
    /// <summary>
    ///     Starts the window process if it isn't running.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous start operation.
    ///     The task result is <see langword="true" /> if the process is connected; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>The person sees the reason for a failed start in Revit.</remarks>
    Task<bool> StartAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Permits the window process to take the focus from Revit.
    /// </summary>
    /// <remarks>The permission ends with the next input of the person.</remarks>
    void AllowForeground();
}
