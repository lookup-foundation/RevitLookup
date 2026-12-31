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

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents the time that the emulated Revit needs to read a member.
/// </summary>
internal record MemberDelay
{
    /// <summary>
    ///     Gets the shortest time.
    /// </summary>
    public TimeSpan Minimum { get; init; }

    /// <summary>
    ///     Gets the longest time.
    /// </summary>
    public TimeSpan Maximum { get; init; }

    /// <summary>
    ///     Selects the time of the next reading.
    /// </summary>
    /// <param name="memberName">The name of the member. The range is the same for all members.</param>
    /// <returns>A random time from <see cref="Minimum" /> to <see cref="Maximum" />.</returns>
    public virtual TimeSpan GetNext(string memberName)
    {
        return Minimum + Random.Shared.NextDouble() * (Maximum - Minimum);
    }
}
