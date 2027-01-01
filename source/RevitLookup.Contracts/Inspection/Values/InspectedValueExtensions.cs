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

namespace RevitLookup.Contracts.Inspection.Values;

/// <summary>
///     Contains extension members for <see cref="InspectedValue" />.
/// </summary>
public static class InspectedValueExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="InspectedValue" />.
    /// </summary>
    /// <param name="value">The value.</param>
    extension(InspectedValue value)
    {
        /// <summary>
        ///     Gets a value indicating whether the value is an object that has no identifier and can open by its path.
        /// </summary>
        public bool CanOpenByPath => value is ColorValue or VectorValue or ForgeTypeIdValue;
    }
}
