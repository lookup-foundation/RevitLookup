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

using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Formats the fields of the open Revit processes as JSON.
/// </summary>
internal static class SessionFields
{
    private static readonly Dictionary<string, Func<OpenSession, string>> Values = new()
    {
        ["id"] = static session => $"{session.ProcessId}",
        ["revitVersion"] = static session => InspectionJson.FormatText(session.RevitVersion),
        ["documents"] = static session => $"[{string.Join(", ", session.Documents.Select(FormatDocument))}]"
    };

    /// <summary>
    ///     Gets the names of the fields.
    /// </summary>
    public static IReadOnlyCollection<string> Names => Values.Keys;

    /// <summary>
    ///     Formats the open Revit processes.
    /// </summary>
    /// <param name="sessions">The open Revit processes.</param>
    /// <param name="fields">The names of the fields.</param>
    /// <returns>The array with one object for each process.</returns>
    public static string Format(IReadOnlyCollection<OpenSession> sessions, IReadOnlyCollection<string> fields)
    {
        return InspectionJson.FormatArray([..sessions.Select(session => InspectionJson.FormatObject(fields.Select(field => (field, Values[field](session)))))]);
    }

    private static string FormatDocument(OpenDocument document)
    {
        return InspectionJson.FormatObject(("name", InspectionJson.FormatText(document.Name)), ("isActive", document.IsActive ? "true" : "false"));
    }
}
