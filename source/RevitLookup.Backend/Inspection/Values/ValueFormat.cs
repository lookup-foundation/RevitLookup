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

using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Represents the limits and the units of the values in one response.
/// </summary>
/// <param name="MaxItemCount">The maximum number of items whose texts a collection contains.</param>
/// <param name="MaxTextLength">The maximum number of characters in a text.</param>
/// <param name="Units">The units of the quantities.</param>
internal readonly record struct ValueFormat(int MaxItemCount, int MaxTextLength, UnitSystem Units);
