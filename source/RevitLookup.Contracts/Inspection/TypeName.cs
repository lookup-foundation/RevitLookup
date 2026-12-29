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

using System.Text;

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Formats the names of types for a text that a person reads.
/// </summary>
internal static class TypeName
{
    /// <summary>
    ///     Removes the namespaces from the full name of a type.
    /// </summary>
    /// <param name="fullName">The name in the format of <see cref="Type.ToString" />, for example <c>System.Collections.Generic.IList`1[Autodesk.Revit.DB.ElementId]</c>.</param>
    /// <returns>The name in the syntax of C#, for example <c>IList&lt;ElementId&gt;</c>.</returns>
    public static string Shorten(string fullName)
    {
        var name = new StringBuilder(fullName.Length);
        var identifierStart = 0;
        var position = 0;

        while (position < fullName.Length)
        {
            var character = fullName[position++];

            switch (character)
            {
                case '.' or '+':
                    name.Length = identifierStart;
                    break;
                case '`':
                    // The number of the type arguments
                    while (position < fullName.Length && char.IsDigit(fullName[position]))
                    {
                        position++;
                    }

                    break;
                case '[' when fullName[position] is ']' or ',':
                    // The brackets of an array contain only commas
                    var arrayEnd = fullName.IndexOf(']', position) + 1;
                    name.Append(fullName, position - 1, arrayEnd - position + 1);
                    position = arrayEnd;
                    break;
                case '[':
                    name.Append('<');
                    identifierStart = name.Length;
                    break;
                case ',':
                    name.Append(", ");
                    identifierStart = name.Length;
                    break;
                case ']':
                    name.Append('>');
                    break;
                case '&':
                    // C# writes a reference before the parameter and not in its type
                    break;
                default:
                    name.Append(character);
                    break;
            }
        }

        return name.ToString();
    }
}
