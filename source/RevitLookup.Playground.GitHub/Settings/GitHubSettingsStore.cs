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

namespace RevitLookup.Playground.GitHub.Settings;

/// <summary>
///     Represents the current settings of the emulated GitHub.
/// </summary>
/// <remarks>A request reads the settings after its delay, therefore a change also applies to the running requests.</remarks>
internal sealed class GitHubSettingsStore
{
    private GitHubSettings _current = new();

    /// <summary>
    ///     Gets or sets the settings.
    /// </summary>
    public GitHubSettings Current
    {
        get => Volatile.Read(ref _current);
        set => Volatile.Write(ref _current, value);
    }
}
