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
///     Represents a failed step of the update.
/// </summary>
public sealed record UpdateFailure
{
    /// <summary>
    ///     Gets or initializes the failed step.
    /// </summary>
    public required UpdateStep Step { get; init; }

    /// <summary>
    ///     Gets or initializes the cause.
    /// </summary>
    public required UpdateFailureCause Cause { get; init; }

    /// <summary>
    ///     Gets or initializes the HTTP status code for <see cref="UpdateFailureCause.Server" />, the exit code for <see cref="UpdateFailureCause.Installer" />, or <see langword="null" /> if the cause has no code.
    /// </summary>
    public int? Code { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether RevitLookup can repeat the step.
    /// </summary>
    /// <value><see langword="false" /> after the third failed installation of the same release.</value>
    public required bool CanRetry { get; init; }
}
