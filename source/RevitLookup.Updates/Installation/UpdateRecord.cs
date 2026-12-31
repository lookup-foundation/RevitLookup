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


using RevitLookup.Contracts.Updates;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Updates.Installation;

/// <summary>
///     Represents the state of the update that the next background process continues.
/// </summary>
internal sealed record UpdateRecord
{
    /// <summary>
    ///     Gets or initializes the releases from the last successful search, or <see langword="null" /> if it found none.
    /// </summary>
    public IReadOnlyList<UpdateRelease>? Releases { get; init; }

    /// <summary>
    ///     Gets or initializes the installer that RevitLookup offers, or <see langword="null" /> for a bundle and for the latest version.
    /// </summary>
    public PublishedFile? File { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether a person requested the installation.
    /// </summary>
    public bool IsInstallationRequested { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the updater started.
    /// </summary>
    public bool IsInstallationStarted { get; init; }

    /// <summary>
    ///     Gets or initializes the number of the failed installations of <see cref="File" />.
    /// </summary>
    public int FailureCount { get; init; }

    /// <summary>
    ///     Gets or initializes the failure of the last installation.
    /// </summary>
    public UpdateFailure? Failure { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the last successful search.
    /// </summary>
    public DateTimeOffset? CheckedAt { get; init; }
}
