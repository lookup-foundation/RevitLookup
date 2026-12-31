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

using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Desktop.Testing.Requests;

/// <summary>
///     Represents an emulated Revit in which some members are slow and the other ones are fast.
/// </summary>
/// <param name="Duration">The time of each slow member.</param>
/// <param name="Names">The names of the slow members.</param>
internal sealed record SlowMembers(TimeSpan Duration, params string[] Names) : MemberDelay
{
    /// <inheritdoc />
    public override TimeSpan GetNext(string memberName)
    {
        return Names.Contains(memberName) ? Duration : TimeSpan.Zero;
    }
}
