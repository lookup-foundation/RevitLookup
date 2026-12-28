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

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Converts the full names of types to the names that C# uses.
/// </summary>
internal static class TypeName
{
    /// <summary>
    ///     Removes the namespaces from the name of a type.
    /// </summary>
    /// <param name="fullName">The name in the format of <see cref="Type.ToString" />.</param>
    /// <returns>The name, for example <c>IList&lt;ElementId&gt;</c>.</returns>
    public static string Shorten(string fullName)
    {
        return Convert(fullName, ShortenIdentifier);
    }

    /// <summary>
    ///     Converts the name of a type to the notation of C# with the namespaces.
    /// </summary>
    /// <param name="fullName">The name in the format of <see cref="Type.ToString" />.</param>
    /// <returns>The name, for example <c>System.Collections.Generic.IList&lt;Autodesk.Revit.DB.ElementId&gt;</c>.</returns>
    public static string Format(string fullName)
    {
        return Convert(fullName, identifier => identifier.ToString().Replace('+', '.'));
    }

    private static string Convert(string fullName, Func<ReadOnlySpan<char>, string> convertIdentifier)
    {
        var name = new StringBuilder();
        var genericDepth = 0;
        var position = 0;

        while (position < fullName.Length)
        {
            var length = fullName.AsSpan(position).IndexOfAny("`[],&*") is var end and >= 0 ? end : fullName.Length - position;
            name.Append(convertIdentifier(fullName.AsSpan(position, length)));
            position += length;

            if (position == fullName.Length)
            {
                break;
            }

            switch (fullName[position])
            {
                case '`':
                    position = fullName.IndexOf('[', position) is var arguments and >= 0 ? arguments : fullName.Length;
                    name.Append(position < fullName.Length ? "<" : string.Empty);
                    genericDepth++;
                    break;
                case '[' when fullName[position + 1] is ']' or ',':
                    var rankEnd = fullName.IndexOf(']', position);
                    name.Append(fullName, position, rankEnd - position + 1);
                    position = rankEnd;
                    break;
                case ']' when genericDepth > 0:
                    name.Append('>');
                    genericDepth--;
                    break;
                case ',':
                    name.Append(", ");
                    break;
                case '*':
                    name.Append('*');
                    break;
            }

            position++;
        }

        return name.ToString();
    }

    private static string ShortenIdentifier(ReadOnlySpan<char> identifier)
    {
        return identifier switch
        {
            "System.Boolean" => "bool",
            "System.Byte" => "byte",
            "System.Char" => "char",
            "System.Decimal" => "decimal",
            "System.Double" => "double",
            "System.Int16" => "short",
            "System.Int32" => "int",
            "System.Int64" => "long",
            "System.Object" => "object",
            "System.Single" => "float",
            "System.String" => "string",
            "System.UInt32" => "uint",
            "System.UInt64" => "ulong",
            "System.Void" => "void",
            _ => identifier[(identifier.LastIndexOfAny('.', '+') + 1)..].ToString()
        };
    }
}
