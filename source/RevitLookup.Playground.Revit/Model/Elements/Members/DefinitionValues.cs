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
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members that describe the definition of a parameter.
/// </summary>
internal static class DefinitionValues
{
    /// <summary>
    ///     Finds the value of a member of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? FindParameterValue(SampleParameter parameter, string memberName)
    {
        return memberName switch
        {
            "GetTypeId" => CreateParameterTypeId(parameter),
            "isBuiltInParameter" => parameter.BuiltInParameter is not null,
            "CanBeAssociatedWithGlobalParameters" => !parameter.IsReadOnly,
            "GetAssociatedGlobalParameter" => InvalidElementId,
            "Description" => "",
            "Value" or "getADocument" => NullObject,
            "AsDoubleInForgeStorageUnit" => parameter.Value is SampleQuantity quantity ? quantity.InternalValue : 0,
            _ => default(SampleValue?)
        };
    }

    /// <summary>
    ///     Finds the value of a member of a definition.
    /// </summary>
    /// <param name="parameter">The parameter with the definition.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleParameter parameter, string memberName)
    {
        return memberName switch
        {
            "InternalVisible" => true,
            // Only a shared parameter is an element of the document
            "Id" => InvalidElementId,
            "GetGroupTypeId" => ForgeTypeId($"autodesk.parameter.group:{CreateIdentifier(parameter.Group)}-1.0.0", parameter.Group),
            "GetTypeId" or "GetParameterTypeId" => CreateParameterTypeId(parameter),
            "GetDataType" => CreateDataType(parameter),
            _ => default(SampleValue?)
        };
    }

    /// <summary>
    ///     Creates the type ID of the parameter. A shared parameter has none.
    /// </summary>
    private static SampleValue CreateParameterTypeId(SampleParameter parameter)
    {
        return parameter.BuiltInParameter is null ? ForgeTypeId("", "") : ForgeTypeId($"autodesk.revit.parameter:{CreateIdentifier(parameter.Name)}-1.0.0", parameter.Name);
    }

    private static SampleValue CreateDataType(SampleParameter parameter)
    {
        return parameter switch
        {
            { Value: SampleQuantity { Kind: QuantityKind.Length } } => ForgeTypeId("autodesk.spec.aec:length-2.0.0", "Length"),
            { Value: SampleQuantity { Kind: QuantityKind.Area } } => ForgeTypeId("autodesk.spec.aec:area-2.0.0", "Area"),
            { Value: SampleQuantity { Kind: QuantityKind.Volume } } => ForgeTypeId("autodesk.spec.aec:volume-2.0.0", "Volume"),
            { Value: SampleQuantity { Kind: QuantityKind.Angle } } => ForgeTypeId("autodesk.spec.aec:angle-2.0.0", "Angle"),
            { StorageType: "System.Int32", Options: ["No", "Yes"] } => ForgeTypeId("autodesk.spec:spec.bool-1.0.0", "Yes/No"),
            { StorageType: "System.Int32" } => ForgeTypeId("autodesk.spec:spec.int64-2.0.0", "Integer"),
            { StorageType: "System.String" } => ForgeTypeId("autodesk.spec:spec.string-2.0.0", "Text"),
            _ => ForgeTypeId("", "")
        };
    }

    /// <summary>
    ///     Creates the last part of a type ID, for example <c>identityData</c>.
    /// </summary>
    private static string CreateIdentifier(string name)
    {
        var words = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant()).Where(char.IsAsciiLetterOrDigit).ToArray();

        return words is [var firstLetter, .. var letters] ? $"{char.ToLowerInvariant(firstLetter)}{new string(letters)}" : "";
    }
}
