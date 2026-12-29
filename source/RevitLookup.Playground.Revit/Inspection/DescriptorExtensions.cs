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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Defines the members that the descriptors of RevitLookup add to the classes of the Revit API.
/// </summary>
internal static class DescriptorExtensions
{
    private const string Boolean = "System.Boolean";
    private const string ElementIds = "System.Collections.Generic.ICollection`1[Autodesk.Revit.DB.ElementId]";
    private const string References = "System.Collections.Generic.IList`1[Autodesk.Revit.DB.Reference]";
    private const string Double = "System.Double";

    /// <summary>
    ///     The type of an extension with parameters. A descriptor doesn't state the type of its value.
    /// </summary>
    private const string Unknown = "System.Object";

    private const string Void = "System.Void";

    private static readonly Dictionary<string, ApiMember[]> Extensions = new()
    {
        ["Autodesk.Revit.DB.Element"] =
        [
            Create("CanBeDeleted", Boolean),
            Create("CanBeMirrored", Boolean),
            Create("ExportId", "System.Guid"),
            Create("GetCheckoutStatus", "Autodesk.Revit.DB.CheckoutStatus"),
            Create("GetJoinedElements", ElementIds),
            Create("GetModelUpdatesStatus", "Autodesk.Revit.DB.ModelUpdatesStatus"),
            Create("IsCategorySupportedByElementIntersectsFilter", Boolean),
            Create("IsSupportedByElementIntersectsFilter", Boolean)
        ],
        ["Autodesk.Revit.DB.HostObject"] = [Create("GetBottomFaces", References), Create("GetSideFaces", References), Create("GetTopFaces", References)],
        ["Autodesk.Revit.DB.Wall"] = [Create("AllowJoinAtEnd", Void), Create("DisallowJoinAtEnd", Void), Create("IsJoinAllowedAtEnd", Boolean)],
        ["Autodesk.Revit.DB.WallType"] = [Create("IsWallTypeValidForFaceWall", Boolean)],
        ["Autodesk.Revit.DB.FamilyInstance"] = [Create("AllowFramingJoinAtEnd", Unknown), Create("CanFlipFramingEnds", Boolean), Create("IsAdaptiveComponentInstance", Boolean), Create("IsMassFamilyInstance", Boolean)],
        ["Autodesk.Revit.DB.Category"] = [Create("GetElements", "System.Collections.Generic.IList`1[Autodesk.Revit.DB.Element]")],
        ["Autodesk.Revit.DB.ExtensibleStorage.Schema"] = [Create("GetElements", "System.Collections.Generic.IList`1[Autodesk.Revit.DB.Element]")],
        ["Autodesk.Revit.DB.BoundingBoxXYZ"] = [Create("Centroid", "Autodesk.Revit.DB.XYZ"), Create("Volume", Double)]
    };

    /// <summary>
    ///     Determines whether a member is an extension with parameters.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the extension has parameters; otherwise, <see langword="false" />.</returns>
    public static bool HasParameters(ApiMember member)
    {
        return member is { Kind: MemberKind.Extension, ReturnType: Unknown };
    }

    /// <summary>
    ///     Finds the members that the descriptor of a class adds.
    /// </summary>
    /// <param name="typeName">The full name of the class.</param>
    /// <returns>The members, or an empty list if the descriptor adds none.</returns>
    public static IReadOnlyList<ApiMember> Get(string typeName)
    {
        return Extensions.TryGetValue(typeName, out var members) ? members : [];
    }

    private static ApiMember Create(string name, string returnType)
    {
        return new ApiMember { Kind = MemberKind.Extension, Name = name, ReturnType = returnType };
    }
}
