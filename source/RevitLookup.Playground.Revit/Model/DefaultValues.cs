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
using Bogus;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Creates the values of the members that the sample doesn't specify.
/// </summary>
/// <param name="session">The session with the document.</param>
/// <param name="catalog">The Revit API of the version.</param>
/// <remarks>The type and the name of the member select a plausible value. The same member of the same object has the same value in each run.</remarks>
internal sealed class DefaultValues(SampleSession session, ApiCatalog catalog)
{
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";

    /// <summary>
    ///     The letters that some private fields have before the name of their property, for example <c>mbIsVisible</c>.
    /// </summary>
    private static readonly string[] FieldPrefixes = ["mb", "mf", "mn", "ms", "m"];

    private static readonly string[] EnabledMembers = ["IsValidObject", "IsVisible", "IsEnabled", "IsActive"];

    /// <summary>
    ///     The members of the wrappers that manage their memory and their access.
    /// </summary>
    private static readonly string[] DisabledMembers = ["IsReadOnly", "allowRefresh", "getAutoDestruct", "isReferenceExplicit", "m_pin"];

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
        if (FindProperty(owner, member) is { } property)
        {
            return owner.FindValue(property.Name) ?? Create(owner, property);
        }

        var random = owner is SampleElement element ? element.CreateRandom(member.Name) : SampleRandom.Create($"{owner.Type}.{owner.Name}.{owner.Description}.{member.Name}");

        return member switch
        {
            { Name: "Clone" } => owner,
            { Name: "GetType" } => new SampleObject(owner.Type, TypeName.Shorten(owner.Type)) { Identity = owner.Type, IsClass = true },
            { Name: "ToString" } => owner.Type is ElementIdType ? owner.Name : owner.Type,
            { Kind: MemberKind.Event } => EventHandlerName.Create(member.ReturnType!),
            { ReturnType: "System.Void" } => NoReturnValue,
            { ReturnType: "System.Boolean" } => CreateFlag(member.Name, random),
            { ReturnType: "System.Double" or "System.Single" } => CreateNumber(member.Name, random),
            { ReturnType: "System.Int16" or "System.Int32" or "System.Int64" or "System.Byte" or "System.UInt32" or "System.UInt64" } => member.Name == "GetHashCode" ? random.Int(0) : random.Int(0, 5),
            { ReturnType: "System.String" } => CreateText(owner, member.Name, random),
            { ReturnType: "System.Guid" } => StableHash.CreateGuid($"{owner.Name}.{member.Name}"),
            { ReturnType: "System.DateTime" } => new DateTime(2026, 1, 1, 8, 0, 0).AddMinutes(random.Int(0, 500_000)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            { ReturnType: "Autodesk.Revit.DB.XYZ" } => CreateVector(member.Name, random),
            { ReturnType: "Autodesk.Revit.DB.UV" } => string.Create(CultureInfo.InvariantCulture, $"{random.Int(0, 100) / 100d}, {random.Int(0, 100) / 100d}"),
            { ReturnType: "Autodesk.Revit.DB.Color" } => NullColor,
            { ReturnType: "Autodesk.Revit.DB.ForgeTypeId" } => ForgeTypeId(DisplayUnit.Millimeters.TypeId, DisplayUnit.Millimeters.Label),
            { ReturnType: ElementIdType } => FindElement(owner, member.Name, random) is { } found ? found : InvalidElementId,
            { ReturnType: "Autodesk.Revit.DB.Document" } => ((owner as SampleElement)?.Document ?? session.Document) is { } document ? document : NullObject,
            { ReturnType: "Autodesk.Revit.ApplicationServices.Application" } => session.Application,
            _ when catalog.GetEnumerationNames(member.ReturnType!) is { } names => Enumeration(names[random.Int(0, names.Count - 1)]),
            _ when GetItemType(member.ReturnType!) is { } itemType => CreateCollection(owner, member.Name, itemType, random),
            _ => CreateObject(owner, member.ReturnType!, random)
        };
    }

    /// <summary>
    ///     Finds the property that reads a private field.
    /// </summary>
    private ApiMember? FindProperty(SampleObject owner, ApiMember member)
    {
        if (member is not { Kind: MemberKind.Field, IsPrivate: true } || FieldPrefixes.FirstOrDefault(prefix => member.Name.StartsWith(prefix, StringComparison.Ordinal)) is not { } fieldPrefix)
        {
            return null;
        }

        var propertyName = member.Name[fieldPrefix.Length..];

        return catalog.GetHierarchy(owner.Type).SelectMany(static type => type.Members).FirstOrDefault(other => other.Kind is MemberKind.Property && other.Name == propertyName && other.ReturnType == member.ReturnType);
    }

    private static bool CreateFlag(string memberName, Randomizer random)
    {
        return memberName switch
        {
            _ when EnabledMembers.Contains(memberName) => true,
            _ when DisabledMembers.Contains(memberName) => false,
            _ when memberName.StartsWith("Can", StringComparison.Ordinal) || memberName.EndsWith("Enabled", StringComparison.Ordinal) => random.Bool(0.85f),
            _ => random.Bool(0.15f)
        };
    }

    private static double CreateNumber(string memberName, Randomizer random)
    {
        return memberName switch
        {
            _ when memberName.Contains("Scale", StringComparison.Ordinal) || memberName.Contains("Factor", StringComparison.Ordinal) => 1,
            _ when memberName.Contains("Angle", StringComparison.Ordinal) || memberName.Contains("Rotation", StringComparison.Ordinal) => Math.Round(random.Int(0, 23) * Math.PI / 12, 10),
            _ when memberName.Contains("Offset", StringComparison.Ordinal) => random.Int(0, 20) / 4d,
            _ => SampleQuantity.FromMillimeters(random.Int(150, 4_500)).InternalValue
        };
    }

    private static SampleValue CreateText(SampleObject owner, string memberName, Randomizer random)
    {
        return memberName is "Name" or "Title" or "FamilyName" ? owner.Name : Text("".OrNull(random.Faker));
    }

    private static SampleValue CreateVector(string memberName, Randomizer random)
    {
        return memberName switch
        {
            "BasisX" or "XVector" or "RightDirection" => Vector(1, 0, 0),
            "BasisY" or "YVector" or "UpDirection" => Vector(0, 1, 0),
            "BasisZ" or "ViewDirection" or "Normal" => Vector(0, 0, 1),
            _ => SampleGeometry.CreatePoint(new SpacePoint(random.Length(0, BuildingLayout.Width), random.Length(0, BuildingLayout.Depth), BuildingLayout.StoreyHeight * random.Int(0, 5)))
        };
    }

    private SampleElement? FindElement(SampleObject owner, string memberName, Randomizer random)
    {
        // An element refers to other elements only in the members that its class specifies
        if (owner is SampleElement)
        {
            return null;
        }

        return CategoriesByName.FirstOrDefault(category => memberName.Contains(category.NamePart, StringComparison.Ordinal)) is { Category: { } category } ? FindElement(category, random) : null;
    }

    private SampleElement? FindElement(string category, Randomizer random)
    {
        return session.Document?.GetElements(category) is { Count: > 0 } elements ? elements[random.Int(0, elements.Count - 1)] : null;
    }

    private SampleValue CreateCollection(SampleObject owner, string memberName, string itemType, Randomizer random)
    {
        if (owner is SampleElement)
        {
            return EmptyCollection;
        }

        if (itemType == ElementIdType)
        {
            return FindElement(owner, memberName, random) is { } element ? Collection([element]) : EmptyCollection;
        }

        if (CategoriesByClass.TryGetValue(itemType, out var categories))
        {
            return Collection(categories.Select(category => FindElement(category, random)).OfType<SampleElement>().ToArray());
        }

        return catalog.HasClass(itemType) ? Collection(Enumerable.Range(1, random.Int(1, 4)).Select(number => new SampleObject(itemType, $"{memberName} {number}")).ToArray()) : EmptyCollection;
    }

    private SampleValue CreateObject(SampleObject owner, string type, Randomizer random)
    {
        if (owner is SampleElement || !catalog.HasClass(type))
        {
            return NullObject;
        }

        if (CategoriesByClass.TryGetValue(type, out var categories))
        {
            return FindElement(categories[0], random) is { } element ? element : NullObject;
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
