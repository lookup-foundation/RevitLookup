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

using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Stores the time of the last reading of each member, which is the expected time for the next object of the same class.
/// </summary>
internal sealed class MemberTimes
{
    private readonly Dictionary<MemberKey, double> _times = [];

    /// <summary>
    ///     Gets or sets the time between a request without members and its response.
    /// </summary>
    public TimeSpan ResponseTime { get; set; }

    /// <summary>
    ///     Determines whether Revit reads a member within the time of one request.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the last reading was fast; <see langword="false" /> if it was slow or if Revit hasn't read the member.</returns>
    public bool IsFast(MemberKey member)
    {
        return _times.TryGetValue(member, out var milliseconds) && milliseconds <= ObjectReader.PortionTime.TotalMilliseconds;
    }

    /// <summary>
    ///     Determines whether a member occupies Revit longer than one request.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the last reading was slow; otherwise, <see langword="false" />.</returns>
    /// <remarks>The windows read the slow members after all others.</remarks>
    public bool IsSlow(MemberKey member)
    {
        return _times.TryGetValue(member, out var milliseconds) && milliseconds > ObjectReader.PortionTime.TotalMilliseconds;
    }

    /// <summary>
    ///     Gets the time of the last reading of a slow member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The time in milliseconds, or <c>0</c> if <see cref="IsSlow" /> is <see langword="false" />.</returns>
    public double GetSlowMilliseconds(MemberKey member)
    {
        return IsSlow(member) ? _times[member] : 0;
    }

    /// <summary>
    ///     Records the time of a reading.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="milliseconds">The time in milliseconds.</param>
    public void Record(MemberKey member, double milliseconds)
    {
        _times[member] = milliseconds;
    }
}
