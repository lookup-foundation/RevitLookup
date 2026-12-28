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

using System.Globalization;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Model.Session;
using RevitLookup.Playground.Model.Units;
using RevitLookup.Playground.RevitApi;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model;

/// <summary>
///     Creates the values of the members that the sample doesn't specify.
/// </summary>
/// <param name="session">The session with the document.</param>
/// <param name="catalog">The Revit API of the version.</param>
/// <remarks>The type and the name of the member select a plausible value. The same member of the same object has the same value in each run.</remarks>
internal sealed class DefaultValues(SampleSession session, ApiCatalog catalog)
{
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";

    private static readonly string[] EnabledMembers = ["IsValidObject", "IsVisible", "IsActive", "HasPhases"];

    private static readonly Dictionary<string, string[]> CategoriesByClass = new()
    {
        ["Autodesk.Revit.DB.Element"] = ["Walls", "Doors", "Floors", "Furniture", "Ducts"],
        ["Autodesk.Revit.DB.HostObject"] = ["Walls", "Floors"],
        ["Autodesk.Revit.DB.FamilyInstance"] = ["Doors", "Furniture", "Windows"],
        ["Autodesk.Revit.DB.Architecture.Room"] = ["Rooms"],
        ["Autodesk.Revit.DB.View"] = ["Views"],
        ["Autodesk.Revit.DB.ViewPlan"] = ["Views"],
        ["Autodesk.Revit.DB.ViewSheet"] = ["Sheets"],
        ["Autodesk.Revit.DB.ViewSchedule"] = ["Schedules"],
        ["Autodesk.Revit.DB.Level"] = ["Levels"],
        ["Autodesk.Revit.DB.Grid"] = ["Grids"],
        ["Autodesk.Revit.DB.Material"] = ["Materials"],
        ["Autodesk.Revit.DB.Wall"] = ["Walls"]
    };

    private static readonly (string NamePart, string Category)[] CategoriesByName = [("Level", "Levels"), ("Material", "Materials"), ("Sheet", "Sheets"), ("View", "Views"), ("Room", "Rooms"), ("Element", "Walls"), ("Host", "Walls")];

    /// <summary>
    ///     Creates the value of a member.
    /// </summary>
    /// <param name="owner">The object with the member.</param>
    /// <param name="member">The member.</param>
    /// <returns>The value.</returns>
    public SampleValue Create(SampleObject owner, ApiMember member)
    {
        var hash = StableHash.Compute($"{owner.Type}.{(owner is SampleElement ? "" : owner.Name)}.{member.Name}");

        return member switch
        {
            { Kind: MemberKind.Event } => NullObject,
            { ReturnType: "System.Void" } => NoReturnValue,
            { ReturnType: "System.Boolean" } => EnabledMembers.Contains(member.Name) || member.Name.StartsWith("Can", StringComparison.Ordinal) || member.Name.EndsWith("Enabled", StringComparison.Ordinal),
            { ReturnType: "System.Double" or "System.Single" } => CreateNumber(member.Name, hash),
            { ReturnType: "System.Int16" or "System.Int32" or "System.Int64" or "System.Byte" or "System.UInt32" or "System.UInt64" } => hash % 6,
            { ReturnType: "System.String" } => CreateText(owner, member.Name, hash),
            { ReturnType: "System.Guid" } => StableHash.CreateGuid($"{owner.Name}.{member.Name}"),
            { ReturnType: "System.DateTime" } => new DateTime(2026, 1, 1, 8, 0, 0).AddMinutes(hash % 500_000).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            { ReturnType: "Autodesk.Revit.DB.XYZ" } => CreateVector(member.Name, hash),
            { ReturnType: "Autodesk.Revit.DB.UV" } => string.Create(CultureInfo.InvariantCulture, $"{hash % 10 / 10d}, {hash / 10 % 10 / 10d}"),
            { ReturnType: "Autodesk.Revit.DB.Color" } => NullColor,
            { ReturnType: "Autodesk.Revit.DB.ForgeTypeId" } => ForgeTypeId(DisplayUnit.Millimeters.TypeId, DisplayUnit.Millimeters.Label),
            { ReturnType: ElementIdType } => FindElement(owner, member.Name, hash) is { } element ? element : InvalidElementId,
            { ReturnType: "Autodesk.Revit.DB.Document" } => ((owner as SampleElement)?.Document ?? session.Document) is { } document ? document : NullObject,
            { ReturnType: "Autodesk.Revit.ApplicationServices.Application" } => session.Application,
            _ when catalog.GetEnumerationNames(member.ReturnType!) is { } names => Enumeration(names[(int)(hash % names.Count)]),
            _ when GetItemType(member.ReturnType!) is { } itemType => CreateCollection(owner, member.Name, itemType, hash),
            _ => CreateObject(owner, member.ReturnType!, hash)
        };
    }

    private static double CreateNumber(string memberName, uint hash)
    {
        return memberName switch
        {
            _ when memberName.Contains("Scale", StringComparison.Ordinal) || memberName.Contains("Factor", StringComparison.Ordinal) => 1,
            _ when memberName.Contains("Angle", StringComparison.Ordinal) || memberName.Contains("Rotation", StringComparison.Ordinal) => Math.Round(hash % 4 * Math.PI / 4, 10),
            _ when memberName.Contains("Offset", StringComparison.Ordinal) => hash % 5 * 0.25,
            _ => Math.Round((150 + hash % 60 * 75) / 304.8, 10)
        };
    }

    private static SampleValue CreateText(SampleObject owner, string memberName, uint hash)
    {
        return memberName switch
        {
            "Name" or "Title" or "FamilyName" => owner.Name,
            _ when hash % 2 == 0 => NullText,
            _ => ""
        };
    }

    private static SampleValue CreateVector(string memberName, uint hash)
    {
        return memberName switch
        {
            "BasisX" or "XVector" or "RightDirection" => Vector(1, 0, 0),
            "BasisY" or "YVector" or "UpDirection" => Vector(0, 1, 0),
            "BasisZ" or "ViewDirection" or "Normal" => Vector(0, 0, 1),
            _ => Vector(hash % 80 / 4d, hash / 80 % 60 / 4d, hash % 5 * 13.125)
        };
    }

    private SampleElement? FindElement(SampleObject owner, string memberName, uint hash)
    {
        // An element refers to other elements only in the members that its class specifies
        if (owner is SampleElement)
        {
            return null;
        }

        return CategoriesByName.FirstOrDefault(category => memberName.Contains(category.NamePart, StringComparison.Ordinal)) is { Category: { } category } ? FindElement(category, hash) : null;
    }

    private SampleElement? FindElement(string category, uint hash)
    {
        return session.Document?.GetElements(category) is { Count: > 0 } elements ? elements[(int)(hash % elements.Count)] : null;
    }

    private SampleValue CreateCollection(SampleObject owner, string memberName, string itemType, uint hash)
    {
        if (owner is SampleElement)
        {
            return EmptyCollection;
        }

        if (itemType == ElementIdType)
        {
            return FindElement(owner, memberName, hash) is { } element ? Collection([element]) : EmptyCollection;
        }

        if (CategoriesByClass.TryGetValue(itemType, out var categories))
        {
            return Collection(categories.Select(category => FindElement(category, hash)).OfType<SampleElement>().ToArray());
        }

        return catalog.HasClass(itemType) ? Collection(Enumerable.Range(1, (int)(1 + hash % 4)).Select(number => new SampleObject(itemType, $"{memberName} {number}")).ToArray()) : EmptyCollection;
    }

    private SampleValue CreateObject(SampleObject owner, string type, uint hash)
    {
        if (owner is SampleElement || !catalog.HasClass(type))
        {
            return NullObject;
        }

        if (CategoriesByClass.TryGetValue(type, out var categories))
        {
            return FindElement(categories[0], hash) is { } element ? element : NullObject;
        }

        return new SampleObject(type, type[(type.LastIndexOf('.') + 1)..]);
    }

    /// <summary>
    ///     Finds the type of the items in the name of a generic collection or an array.
    /// </summary>
    private static string? GetItemType(string type)
    {
        if (type.EndsWith("[]", StringComparison.Ordinal))
        {
            return type[..^2];
        }

        return type.StartsWith("System.Collections.Generic.", StringComparison.Ordinal) && type.IndexOf('[') is var start and > 0 ? type[(start + 1)..^1] : null;
    }
}
