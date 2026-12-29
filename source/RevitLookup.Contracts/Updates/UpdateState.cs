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

namespace RevitLookup.Contracts.Updates;

/// <summary>
///     Represents the state of the update at one moment.
/// </summary>
public sealed record UpdateState
{
    /// <summary>
    ///     Gets or initializes the stage of the update.
    /// </summary>
    public required UpdateStage Stage { get; init; }

    /// <summary>
    ///     Gets or initializes the latest release for this version of Revit, or <see langword="null" /> if RevitLookup hasn't found one.
    /// </summary>
    /// <remarks>In the stage <see cref="UpdateStage.Latest" />, the release is not later than the installed version.</remarks>
    public UpdateRelease? Release { get; init; }

    /// <summary>
    ///     Gets or initializes the number of downloaded bytes in the stage <see cref="UpdateStage.Downloading" />.
    /// </summary>
    public long? DownloadedSize { get; init; }

    /// <summary>
    ///     Gets or initializes the failure in the stage <see cref="UpdateStage.Failed" />.
    /// </summary>
    public UpdateFailure? Failure { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the last successful search, or <see langword="null" /> before the first one.
    /// </summary>
    public DateTimeOffset? CheckedAt { get; init; }
}
