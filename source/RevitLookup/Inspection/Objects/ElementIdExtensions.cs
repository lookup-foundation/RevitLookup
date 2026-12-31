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

namespace RevitLookup.Inspection.Objects;

/// <summary>
///     Provides extension methods for the IDs of elements in every version of Revit.
/// </summary>
internal static class ElementIdExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="ElementId" />.
    /// </summary>
    /// <param name="elementId">The ID.</param>
    extension(ElementId elementId)
    {
        /// <summary>
        ///     Converts the ID to a number.
        /// </summary>
        /// <returns>The number of the ID.</returns>
        public long ToInt64()
        {
#if REVIT2024_OR_GREATER
            return elementId.Value;
#else
            return elementId.IntegerValue;
#endif
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="Element" />.
    /// </summary>
    /// <param name="element">The element.</param>
    extension(Element element)
    {
        /// <summary>
        ///     Finds the ID that selects the element in its document.
        /// </summary>
        /// <returns>The number of the ID, or <see langword="null" /> if the element has no document or no valid ID.</returns>
        public long? FindId()
        {
            return element.Document is not null && element.Id != ElementId.InvalidElementId ? element.Id.ToInt64() : null;
        }
    }

    /// <summary>
    ///     Defines extensions for the number of an ID.
    /// </summary>
    /// <param name="value">The number.</param>
    extension(long value)
    {
        /// <summary>
        ///     Converts the number to an ID.
        /// </summary>
        /// <returns>The ID, or <see langword="null" /> if this version of Revit has no ID with the number.</returns>
        /// <remarks>Before Revit 2024, an ID has 32 bits.</remarks>
        // ReSharper disable once ReturnTypeCanBeNotNullable
        public ElementId? ToElementId()
        {
#if REVIT2024_OR_GREATER
            return new ElementId(value);
#else
            return value is >= int.MinValue and <= int.MaxValue ? new ElementId((int)value) : null;
#endif
        }
    }
}
