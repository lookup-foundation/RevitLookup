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

namespace RevitLookup.Cli.Output;

/// <summary>
///     Formats the names of classes for a table.
/// </summary>
internal static partial class TypeName
{
    /// <summary>
    ///     Removes the namespaces from the full name of a class.
    /// </summary>
    /// <param name="fullName">The full name, for example <c>System.Collections.Generic.IList`1[Autodesk.Revit.DB.ElementId]</c>.</param>
    /// <returns>The name in the syntax of C#, for example <c>IList&lt;ElementId&gt;</c>.</returns>
    public static string Shorten(string fullName)
    {
        var name = QualifierPattern.Replace(fullName, "");
        name = ArgumentsStartPattern.Replace(name, "<");
        name = ArgumentsEndPattern.Replace(name, ">");

        return ArgumentSeparatorPattern.Replace(name, ", ");
    }

    [GeneratedRegex(@"[\w.]+[.+]|`\d+")]
    private static partial Regex QualifierPattern { get; }

    [GeneratedRegex(@"\[(?=\w)")]
    private static partial Regex ArgumentsStartPattern { get; }

    [GeneratedRegex(@"(?<![\[,])\]")]
    private static partial Regex ArgumentsEndPattern { get; }

    [GeneratedRegex(@"(?<=[\w>\]]),(?=\w)")]
    private static partial Regex ArgumentSeparatorPattern { get; }
}
