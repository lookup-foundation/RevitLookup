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

using System.Globalization;

namespace RevitLookup.Desktop.Sections.About;

/// <summary>
///     Writes the dates of the section.
/// </summary>
internal static class DateText
{
    /// <summary>
    ///     Writes the date of a moment with the name of its month.
    /// </summary>
    /// <param name="localTime">The moment in the time zone of the person.</param>
    /// <returns>The date, for example <c>9 March 2027</c>.</returns>
    public static string Format(DateTimeOffset localTime)
    {
        return localTime.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
    }
}
