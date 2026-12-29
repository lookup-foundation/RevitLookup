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
    ///     The full name of the class from which every class derives.
    /// </summary>
    public const string Root = "System.Object";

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

    /// <summary>
    ///     Converts the name of a type to the name that compiles in an add-in.
    /// </summary>
    /// <param name="fullName">The name in the format of <see cref="Type.ToString" />.</param>
    /// <returns>The name with its namespace, for example <c>System.Collections.Generic.IList&lt;ElementId&gt;</c>.</returns>
    /// <remarks>The types of <c>Autodesk.Revit.DB</c> and <c>Autodesk.Revit.UI</c> have no namespace, because the template of an add-in imports both. In Revit 2021–2027, their names differ from each other and from the ones that the .NET SDK imports.</remarks>
    public static string FormatCode(string fullName)
    {
        return Convert(fullName, FormatCodeIdentifier);
    }

    /// <summary>
    ///     Determines whether the name contains a type parameter of a generic method.
    /// </summary>
    /// <param name="fullName">The name in the format of <see cref="Type.ToString" />.</param>
    /// <returns><see langword="true" /> if a part of the name has no namespace, for example <c>T</c>; otherwise, <see langword="false" />.</returns>
    public static bool HasTypeParameter(string fullName)
    {
        var hasTypeParameter = false;
        Convert(fullName, identifier =>
        {
            hasTypeParameter |= identifier is not [] && !identifier.Contains('.');

            return string.Empty;
        });

        return hasTypeParameter;
    }

    /// <summary>
    ///     Finds the type of the items of an array or of a generic collection.
    /// </summary>
    /// <param name="fullName">The name in the format of <see cref="Type.ToString" />.</param>
    /// <returns>The name of the type with its namespace, or <see langword="null" /> if the type has no single type of the items.</returns>
    public static string? FindItemType(string fullName)
    {
        if (fullName.EndsWith("[]", StringComparison.Ordinal))
        {
            return fullName[..^2];
        }

        return fullName.StartsWith("System.Collections.Generic.", StringComparison.Ordinal) && fullName.IndexOf("`1[", StringComparison.Ordinal) is var arity and > 0 ? fullName[(arity + 3)..^1] : null;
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
        return GetKeyword(identifier) ?? identifier[(identifier.LastIndexOfAny('.', '+') + 1)..].ToString();
    }

    private static string FormatCodeIdentifier(ReadOnlySpan<char> identifier)
    {
        var nameStart = identifier.LastIndexOf('.') + 1;
        var isImported = identifier[..nameStart] is "Autodesk.Revit.DB." or "Autodesk.Revit.UI.";

        return GetKeyword(identifier) ?? (isImported ? identifier[nameStart..] : identifier).ToString().Replace('+', '.');
    }

    private static string? GetKeyword(ReadOnlySpan<char> identifier)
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
            _ => null
        };
    }
}
