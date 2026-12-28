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

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents the members that occupied the thread of Revit longer than one portion.
/// </summary>
/// <remarks>The windows read these members after all others.</remarks>
internal sealed class SlowMembers
{
    private readonly HashSet<MemberKey> _members = [];

    /// <summary>
    ///     Determines whether the last reading of a member was slow.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the reading was slow; otherwise, <see langword="false" />.</returns>
    public bool Contains(MemberKey member)
    {
        return _members.Contains(member);
    }

    /// <summary>
    ///     Records the time of a reading.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="milliseconds">The time in milliseconds.</param>
    public void Record(MemberKey member, double milliseconds)
    {
        if (milliseconds > ObjectReader.PortionTime.TotalMilliseconds)
        {
            _members.Add(member);
        }
        else
        {
            _members.Remove(member);
        }
    }
}
