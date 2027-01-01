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

using RevitLookup.Desktop.Inspector.Comparison.Distributions;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Represents the value of the table on which a command acts.
/// </summary>
/// <param name="Member">The member.</param>
/// <param name="Value">The value, or <see langword="null" /> if Revit hasn't returned it.</param>
internal sealed record ValueCell(ComparedMemberRow Member, ValueFrequency? Value);
