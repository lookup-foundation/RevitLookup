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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Provides extension methods for the classes of the Revit API.
/// </summary>
internal static class TypeExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Type" />.
    /// </summary>
    /// <param name="type">The class.</param>
    extension(Type type)
    {
        /// <summary>
        ///     Checks the name of the class.
        /// </summary>
        /// <param name="name">The name with the namespace, with a part of it, or without it.</param>
        /// <returns><see langword="true" /> if the class has the name; otherwise, <see langword="false" />.</returns>
        /// <remarks>The comparison ignores the case.</remarks>
        public bool IsNamed(string name)
        {
            var fullName = type.ToString();

            return fullName.EndsWith(name, StringComparison.OrdinalIgnoreCase) && (fullName.Length == name.Length || fullName[fullName.Length - name.Length - 1] == '.');
        }
    }
}
