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

using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the element with the facts of the project.
/// </summary>
internal static class ProjectInformation
{
    /// <summary>
    ///     The ID of the element. No other element of the model has the number.
    /// </summary>
    private const long Id = 1_901;

    /// <summary>
    ///     Creates the element.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The element.</returns>
    public static ProjectElement Create(SampleDocument document)
    {
        return new ProjectElement(document, "Autodesk.Revit.DB.ProjectInfo", "Project Information", Id) { Values = FindValue };
    }

    private static SampleValue? FindValue(string memberName)
    {
        return memberName switch
        {
            "Name" => "Snowdon Towers",
            "Number" => "2026-014",
            "BuildingName" => "Snowdon Towers, Building A",
            "Address" => "1200 Market Street, Springfield",
            "ClientName" => "Snowdon Development",
            "IssueDate" => "2026-03-16",
            "OrganizationName" => "Autodesk",
            "OrganizationDescription" => "Architecture and engineering",
            "Author" => "Autodesk",
            "Status" => "Design Development",
            "CanBeDeleted" => false,
            _ => default(SampleValue?)
        };
    }
}
