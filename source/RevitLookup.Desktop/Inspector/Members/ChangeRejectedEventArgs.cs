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
///     Represents the data of the <see cref="MemberListStep.ChangeRejected" /> event.
/// </summary>
/// <param name="reason">The reason, or <see langword="null" /> after a person changes the text again.</param>
internal sealed class ChangeRejectedEventArgs(string? reason) : EventArgs
{
    /// <summary>
    ///     Gets the reason, or <see langword="null" /> after a person changes the text again.
    /// </summary>
    public string? Reason { get; } = reason;
}
