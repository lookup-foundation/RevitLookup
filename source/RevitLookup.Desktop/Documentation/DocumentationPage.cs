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

using System.Security.Cryptography;
using System.Text;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Documentation;

/// <summary>
///     Finds the pages of types and members in the references of the Revit API and .NET.
/// </summary>
/// <remarks>
///     <para>Autodesk creates its reference with the <see href="https://github.com/EWSoftware/SHFB">Sandcastle Help File Builder</see>. The name of a page is the MD5 hash of the documentation ID as a <see cref="Guid" />, and the name is the same in each version that has the member.</para>
///     <para>The site of Autodesk has the pages only since Revit 2025. <see href="https://www.revitapidocs.com" /> has them for each supported version.</para>
/// </remarks>
internal static class DocumentationPage
{
    private const string ReflectedType = "System.RuntimeType";

    /// <summary>
    ///     Finds the page of a type.
    /// </summary>
    /// <param name="typeName">The name in the format of <see cref="Type.ToString" />.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The address, or <see langword="null" /> if neither reference contains the type.</returns>
    public static Uri? Find(string typeName, string revitVersion)
    {
        var name = GetDefinition(typeName);

        return CreateAddress(name, $"T:{name}", revitVersion);
    }

    /// <summary>
    ///     Finds the page of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The address, or <see langword="null" /> if neither reference contains the member.</returns>
    /// <remarks>The references contain neither the extensions of RevitLookup, nor the parameters of an element, nor private members. The name of a generic method requires the number of its type parameters, which Revit doesn't return.</remarks>
    public static Uri? Find(InspectedMember member, string revitVersion)
    {
        var parameterTypes = (member.Parameters ?? []).Select(parameter => parameter.Type).ToArray();
        if (GetPrefix(member.Kind) is not { } prefix || member.Has(MemberAttribute.Private) || parameterTypes.Append(member.ReturnType).Any(TypeName.HasTypeParameter))
        {
            return null;
        }

        var name = $"{GetDefinition(member.DeclaringType)}.{member.Name}";
        var parameters = parameterTypes.Length == 0 ? string.Empty : $"({string.Join(',', parameterTypes.Select(FormatParameter))})";

        return CreateAddress(name, $"{prefix}:{name}{parameters}", revitVersion);
    }

    private static Uri? CreateAddress(string name, string documentationId, string revitVersion)
    {
        if (name.StartsWith("Autodesk.Revit.", StringComparison.Ordinal))
        {
            // The hash is the name of a file, and its strength has no meaning here
            var page = new Guid(MD5.HashData(Encoding.UTF8.GetBytes(documentationId)));

            return new Uri($"https://www.revitapidocs.com/{GetRelease(revitVersion)}/{page}.htm");
        }

        var isDocumented = name.StartsWith("System.", StringComparison.Ordinal) || name.StartsWith("Microsoft.Win32.", StringComparison.Ordinal);

        return isDocumented ? new Uri($"https://learn.microsoft.com/dotnet/api/{name.Replace('`', '-').ToLowerInvariant()}") : null;
    }

    // The site describes Revit 2021 only with its update 2021.1
    private static string GetRelease(string revitVersion)
    {
        return revitVersion is "2021" ? "2021.1" : revitVersion;
    }

    private static char? GetPrefix(MemberKind kind)
    {
        return kind switch
        {
            MemberKind.Property => 'P',
            MemberKind.Method => 'M',
            MemberKind.Field => 'F',
            MemberKind.Event => 'E',
            _ => null
        };
    }

    // A page describes the definition of a generic type, for example List`1
    private static string GetDefinition(string typeName)
    {
        var name = typeName is ReflectedType ? typeof(Type).FullName! : typeName;
        var argumentStart = name.IndexOf('[');

        return (argumentStart < 0 ? name : name[..argumentStart]).Replace('+', '.');
    }

    // The documentation ID of List`1[System.String] is List{System.String}
    private static string FormatParameter(string typeName)
    {
        var name = new StringBuilder();
        var argumentDepth = 0;

        for (var position = 0; position < typeName.Length; position++)
        {
            switch (typeName[position])
            {
                case '`':
                    position = typeName.IndexOf('[', position);
                    name.Append('{');
                    argumentDepth++;
                    break;
                case ']' when argumentDepth > 0 && typeName[position - 1] is not '[' and not ',':
                    name.Append('}');
                    argumentDepth--;
                    break;
                case '+':
                    name.Append('.');
                    break;
                case '&':
                    name.Append('@');
                    break;
                case var character:
                    name.Append(character);
                    break;
            }
        }

        return name.ToString();
    }
}
