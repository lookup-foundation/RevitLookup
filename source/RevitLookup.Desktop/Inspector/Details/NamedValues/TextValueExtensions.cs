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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Inspector.Details.NamedValues;

/// <summary>
///     Contains extension members for <see cref="TextValue" />.
/// </summary>
internal static class TextValueExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="TextValue" />.
    /// </summary>
    /// <param name="value">The text.</param>
    extension(TextValue value)
    {
        /// <summary>
        ///     Gets the number of the characters in the full text.
        /// </summary>
        public int FullLength => Math.Max(value.Length ?? 0, value.Text.Length);

        /// <summary>
        ///     Gets a value indicating whether the value contains only the start of the text.
        /// </summary>
        public bool IsCut => value.FullLength > value.Text.Length;

        /// <summary>
        ///     Gets a value indicating whether the text is longer than a line of the details.
        /// </summary>
        public bool IsLong => value.FullLength > Picture.MaxLineLength || value.Text.Contains('\n');
    }
}
