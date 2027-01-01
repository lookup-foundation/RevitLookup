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

namespace RevitLookup.Desktop.Sections.RevitIni.Format;

/// <summary>
///     Represents the section and the name that identify an entry.
/// </summary>
/// <param name="Section">The name of the section, or an empty string for an entry before the first section.</param>
/// <param name="Name">The name of the entry in its section.</param>
/// <remarks>As in Windows, the comparison ignores the case.</remarks>
internal readonly record struct EntryKey(string Section, string Name)
{
    /// <inheritdoc />
    public bool Equals(EntryKey other)
    {
        return Section.Equals(other.Section, StringComparison.OrdinalIgnoreCase) && Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Section), StringComparer.OrdinalIgnoreCase.GetHashCode(Name));
    }
}
