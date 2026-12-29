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

using System.Windows.Input;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Editing;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents the data for the view of a value.
/// </summary>
/// <param name="Member">The member with its value, its exception, or its state.</param>
/// <param name="OpenCommand">The command that opens the value.</param>
/// <param name="DecimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
internal sealed record MemberContent(InspectedMember Member, ICommand OpenCommand, int? DecimalDigitCount)
{
    /// <summary>
    ///     Gets the field that replaces the value during a change, or <see langword="null" />.
    /// </summary>
    public ValueEditor? Editor { get; init; }

    /// <summary>
    ///     Gets a value indicating whether Revit rejected the last evaluation outside a transaction.
    /// </summary>
    public bool IsTransactionRequired { get; init; }
}
