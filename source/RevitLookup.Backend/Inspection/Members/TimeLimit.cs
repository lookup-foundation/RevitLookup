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

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Represents the time limit of a request that reads members.
/// </summary>
/// <param name="timeProvider">The clock of the limit.</param>
/// <param name="duration">The time from the start of the request to the limit.</param>
internal sealed class TimeLimit(TimeProvider timeProvider, TimeSpan duration)
{
    private readonly long _start = timeProvider.GetTimestamp();

    /// <summary>
    ///     Gets or sets a value indicating whether the request read a member.
    /// </summary>
    public bool IsMemberRead { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the request returns the remaining members without their values.
    /// </summary>
    /// <remarks>The request reads at least one member, regardless of its time.</remarks>
    public bool IsExpired => IsMemberRead && timeProvider.GetElapsedTime(_start) >= duration;
}
