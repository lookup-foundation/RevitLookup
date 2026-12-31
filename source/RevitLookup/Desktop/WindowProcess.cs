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


using RevitLookup.Backend.Desktop;
using RevitLookup.Channel.Desktop;

namespace RevitLookup.Desktop;

/// <summary>
///     Represents the window process of the add-in.
/// </summary>
/// <param name="launcher">The launcher that starts the process and observes its connection.</param>
internal sealed class WindowProcess(DesktopLauncher launcher) : IWindowProcess
{
    /// <inheritdoc />
    public Task<bool> StartAsync(CancellationToken cancellationToken)
    {
        return launcher.StartAsync(isRequestedByPerson: true, cancellationToken);
    }

    /// <inheritdoc />
    public void AllowForeground()
    {
        launcher.AllowForeground();
    }
}
