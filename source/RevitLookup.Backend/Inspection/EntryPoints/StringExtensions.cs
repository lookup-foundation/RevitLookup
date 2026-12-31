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

using System.Text.RegularExpressions;

namespace RevitLookup.Backend.Inspection.EntryPoints;

/// <summary>
///     Contains extension members for <see cref="string" /> to show a name of the Revit API to a person.
/// </summary>
internal static class StringExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="string" />.
    /// </summary>
    /// <param name="name">The name in the Revit API, for example <c>ArchitecturalWall</c>.</param>
    extension(string name)
    {
        /// <summary>
        ///     Separates the words of the name.
        /// </summary>
        /// <returns>The words, for example <c>Architectural Wall</c>.</returns>
        public string SeparateWords()
        {
            return Regex.Replace(name, "(?<=[a-z])(?=[A-Z0-9])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
        }
    }
}
