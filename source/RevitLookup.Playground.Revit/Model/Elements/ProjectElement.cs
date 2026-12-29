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

using RevitLookup.Playground.Revit.Model.Elements.Members;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an element that the tree doesn't show, for example a phase or a view template.
/// </summary>
/// <param name="document">The document that contains the element.</param>
/// <param name="type">The full name of the class.</param>
/// <param name="name">The name of the element.</param>
/// <param name="id">The ID of the element.</param>
internal sealed class ProjectElement(SampleDocument document, string type, string name, long id) : SampleObject(type, name)
{
    private const string ElementType = "Autodesk.Revit.DB.Element";

    /// <summary>
    ///     The first ID of each kind. No other element of the model has these numbers.
    /// </summary>
    private const long FirstPhaseId = 2_001;

    private const long FirstDesignOptionId = 2_101;
    private const long FirstGroupId = 2_201;
    private const long FirstRevisionId = 2_301;
    private const long FirstViewTemplateId = 2_401;
    private const long FirstFilterId = 2_501;
    private const long FirstPatternId = 2_601;
    private const long FirstTitleBlockId = 2_701;
    private const long FirstAssemblyId = 2_801;
    private const long FirstFamilyId = 3_001;
    private const long FirstTextTypeId = 2_901;
    private const long FirstAssetId = 100_000;
    private const long FirstGridLineId = 50_000_000;

    /// <summary>
    ///     Gets the names of the phases in the order of the time.
    /// </summary>
    public static IReadOnlyList<string> PhaseNames { get; } = ["Existing", "New Construction"];

    private static readonly string[] DesignOptions = ["Option 1 (primary)", "Option 2", "Option 3"];
    private static readonly string[] Groups = ["Open Office Bay", "Meeting Room Set", "Lobby Seating", "Restroom Core", "Typical Office", "Break Area"];
    private static readonly string[] Revisions = ["Issued for Design Development", "Coordination Update", "Issued for Permit", "Owner Comments"];
    private static readonly string[] ViewTemplates = ["Architectural Plan", "Furniture Plan", "Presentation Plan", "Coordination Plan", "Room Data Plan"];
    private static readonly string[] Filters = ["Fire-Rated Walls", "Demolished Elements", "Structural Walls", "Supply Air", "Existing Elements"];
    private static readonly string[] Patterns = ["Solid fill", "Diagonal crosshatch", "Sand - Dense", "Brick 215 x 65", "Wood 1", "Plywood", "Concrete", "Gypsum - Plaster", "Vertical 150"];
    private static readonly string[] TitleBlocks = ["A0 Metric", "A1 Metric", "A2 Metric", "A3 Metric"];
    private static readonly string[] AssetKinds = ["Appearance", "Structural", "Thermal", "Embodied Carbon"];
    private static readonly string[] TextTypes = ["Schedule Title 3.5 mm", "Schedule Header 2.5 mm", "Schedule Body 2 mm"];
    private static readonly string[] Assemblies = ["Entrance Canopy", "Stair Tower Frame", "Roof Truss T1"];

    /// <inheritdoc />
    public override string Text => $"{Name}, ID{id}";

    /// <inheritdoc />
    public override string Identity => $"{document.Id}/{id}";

    /// <summary>
    ///     Gets the number of the design options.
    /// </summary>
    public static int DesignOptionCount => DesignOptions.Length;

    /// <summary>
    ///     Gets the number of the groups.
    /// </summary>
    public static int GroupCount => Groups.Length;

    /// <summary>
    ///     Gets the number of the revisions.
    /// </summary>
    public static int RevisionCount => Revisions.Length;

    /// <summary>
    ///     Gets the number of the view templates.
    /// </summary>
    public static int ViewTemplateCount => ViewTemplates.Length;

    /// <summary>
    ///     Gets the number of the view filters.
    /// </summary>
    public static int FilterCount => Filters.Length;

    /// <summary>
    ///     Gets the number of the assemblies.
    /// </summary>
    public static int AssemblyCount => Assemblies.Length;

    /// <summary>
    ///     Creates a phase of the project.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position of the phase in <see cref="PhaseNames" />.</param>
    /// <returns>The phase.</returns>
    public static ProjectElement CreatePhase(SampleDocument document, int index)
    {
        return new ProjectElement(document, "Autodesk.Revit.DB.Phase", PhaseNames[index], FirstPhaseId + index);
    }

    /// <summary>
    ///     Creates a design option.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="DesignOptionCount" />.</param>
    /// <returns>The design option.</returns>
    public static ProjectElement CreateDesignOption(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, DesignOptions[index], FirstDesignOptionId + index);
    }

    /// <summary>
    ///     Creates a group of model elements.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="GroupCount" />.</param>
    /// <returns>The group.</returns>
    public static ProjectElement CreateGroup(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, Groups[index], FirstGroupId + index);
    }

    /// <summary>
    ///     Creates a revision of the sheets.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="RevisionCount" />.</param>
    /// <returns>The revision.</returns>
    public static ProjectElement CreateRevision(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, $"Seq. {index + 1} - {Revisions[index]}", FirstRevisionId + index);
    }

    /// <summary>
    ///     Creates a view template.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="ViewTemplateCount" />.</param>
    /// <returns>The view template.</returns>
    public static ProjectElement CreateViewTemplate(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, ViewTemplates[index], FirstViewTemplateId + index);
    }

    /// <summary>
    ///     Creates a text type of the schedules.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position: the title, the header, or the body.</param>
    /// <returns>The text type.</returns>
    public static ProjectElement CreateTextType(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, TextTypes[index], FirstTextTypeId + index);
    }

    /// <summary>
    ///     Creates a filter of the views.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="FilterCount" />.</param>
    /// <returns>The filter.</returns>
    public static ProjectElement CreateFilter(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, Filters[index], FirstFilterId + index);
    }

    /// <summary>
    ///     Creates a fill pattern of the materials.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="name">The name of the pattern.</param>
    /// <returns>The fill pattern.</returns>
    public static ProjectElement CreatePattern(SampleDocument document, string name)
    {
        return new ProjectElement(document, ElementType, name, FirstPatternId + Patterns.IndexOf(name));
    }

    /// <summary>
    ///     Creates an assembly of structural elements.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="AssemblyCount" />.</param>
    /// <returns>The assembly.</returns>
    public static ProjectElement CreateAssembly(SampleDocument document, int index)
    {
        return new ProjectElement(document, ElementType, Assemblies[index], FirstAssemblyId + index);
    }

    /// <summary>
    ///     Creates an asset of a material.
    /// </summary>
    /// <param name="material">The material.</param>
    /// <param name="kind">The use of the asset, for example <c>Thermal</c>.</param>
    /// <returns>The asset with the name of the material.</returns>
    public static ProjectElement CreateAsset(SampleElement material, string kind)
    {
        return new ProjectElement(material.Document, ElementType, $"{material.Name} ({kind})", FirstAssetId + material.Index * 10 + AssetKinds.IndexOf(kind));
    }

    /// <summary>
    ///     Creates a line between the panels of a curtain wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="number">The number of the line in the wall.</param>
    /// <returns>The line.</returns>
    public static ProjectElement CreateGridLine(SampleElement wall, int number)
    {
        return new ProjectElement(wall.Document, ElementType, "Curtain Wall Grid", FirstGridLineId + wall.Index * 1000L + number);
    }

    /// <summary>
    ///     Creates the title block of a sheet.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="heightMillimeters">The height of the sheet.</param>
    /// <returns>The title block for the format of ISO 216.</returns>
    public static ProjectElement CreateTitleBlock(SampleDocument document, double heightMillimeters)
    {
        var index = heightMillimeters switch
        {
            > 800 => 0,
            > 500 => 1,
            > 400 => 2,
            _ => 3
        };

        return new ProjectElement(document, ElementType, TitleBlocks[index], FirstTitleBlockId + index);
    }

    /// <summary>
    ///     Creates the family of a type.
    /// </summary>
    /// <param name="elementType">The type.</param>
    /// <returns>The family. The types of one family return the same one.</returns>
    public static ProjectElement CreateFamily(SampleElement elementType)
    {
        var name = FamilyNames.Get(elementType.Category, elementType.Name);
        var familyIndex = elementType.Category.TypeNames.Select(typeName => FamilyNames.Get(elementType.Category, typeName)).Distinct().Index().First(family => family.Item == name).Index;

        return new ProjectElement(elementType.Document, "Autodesk.Revit.DB.Family", name, FirstFamilyId + SampleCategory.All.Index().First(item => item.Item == elementType.Category).Index * 100 + familyIndex)
        {
            Values = memberName => memberName switch
            {
                "FamilyCategory" => elementType.Category.CreateObject(elementType.Document),
                "GetFamilySymbolIds" => Collection(elementType.Document.GetElementTypes(elementType.Category.Name).Where(symbol => FamilyNames.Get(symbol.Category, symbol.Name) == name).ToArray()),
                "IsEditable" or "IsUserCreated" => true,
                "IsInPlace" or "IsOwnerFamily" or "IsConceptualMassFamily" or "IsCurtainPanelFamily" or "isConceptualMassFamily" or "isCurtainPanelFamily" => false,
                "HasLargeSketches" => false,
                "IsParametric" => true,
                "FamilyCategoryId" => elementType.Category.CreateObject(elementType.Document),
                "CanHaveStructuralSection" => elementType.Category.Name.StartsWith("Structural", StringComparison.Ordinal),
                "StructuralMaterialType" => Enumeration(FamilyInstanceValues.GetStructuralMaterialType(elementType)),
                "StructuralSectionShape" => Enumeration("NotDefined"),
                "ShowSpatialElementCalculationPoint" => FamilyInstanceValues.HasCalculationPoint(elementType),
                "StructuralCodeName" or "StructuralFamilyNameKey" => "",
                // Only the family of a curtain panel with a pattern has the spacing
                "CurtainPanelTilePattern" or "CurtainPanelHorizontalSpacing" or "CurtainPanelVerticalSpacing" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family is not a curtain panel family."),
                "FamilyPlacementType" => Enumeration(elementType.Category.Name switch
                {
                    "Doors" or "Windows" => "OneLevelBasedHosted",
                    "Structural Columns" => "TwoLevelsBased",
                    "Structural Framing" => "CurveDrivenStructural",
                    "Lighting Fixtures" or "Electrical Fixtures" => "WorkPlaneBased",
                    _ => "OneLevelBased"
                }),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the sketch of a wall or a floor.
    /// </summary>
    /// <param name="owner">The element with the sketch.</param>
    /// <returns>The sketch. Its ID follows the one of the element.</returns>
    public static ProjectElement CreateSketch(SampleElement owner)
    {
        return new ProjectElement(owner.Document, ElementType, "Sketch", owner.Id + 1);
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return base.GetValue(memberName) ?? memberName switch
        {
            "Id" => new SampleObject("Autodesk.Revit.DB.ElementId", $"{id}"),
            "Name" => Name,
            "UniqueId" => $"{StableHash.CreateGuid($"{id}")}-{id:x8}",
            "Document" => document,
            "VersionGuid" or "ExportId" => StableHash.CreateGuid($"{id}:{memberName}"),
            "WorksetId" => new SampleObject("Autodesk.Revit.DB.WorksetId", "0") { Identity = $"{document.Id}/0" },
            "Pinned" or "ViewSpecific" or "IsTransient" or "IsExternalFileReference" or "RefersToExternalResourceReferences" or "IsMonitoringLinkElement" or "IsMonitoringLocalElement" => false,
            "ArePhasesModifiable" or "IsCategorySupportedByElementIntersectsFilter" or "IsSupportedByElementIntersectsFilter" => false,
            "Category" or "DesignOption" or "Location" or "BoundingBox" or "Geometry" or "GetEntity" => NullObject,
            "LevelId" or "OwnerViewId" or "GroupId" or "AssemblyInstanceId" or "CreatedPhaseId" or "DemolishedPhaseId" or "GetTypeId" => InvalidElementId,
            "IsValidObject" or "IsModifiable" => true,
            "IsHidden" or "IsPhaseCreatedValid" or "IsPhaseDemolishedValid" or "IsCreatedPhaseOrderValid" or "IsDemolishedPhaseOrderValid" => false,
            "GetValidTypes" or "GetEntitySchemaGuids" => EmptyCollection,
            "CanBeDeleted" or "CanBeHidden" or "CanBeLocked" or "CanBeMirrored" or "CanHaveTypeAssigned" or "HasPhases" => false,
            "GetCheckoutStatus" => Enumeration("NotOwned"),
            "GetModelUpdatesStatus" => Enumeration("CurrentWithCentral"),
            "GetPhaseStatus" => Enumeration("None"),
            "GetDependentElements" => Collection([this]),
            "Parameters" or "ParametersMap" or "GetOrderedParameters" or "EvaluateAllParameterValues" or "GetSubelements" or "GetJoinedElements" => EmptyCollection,
            "GetMonitoredLinkElementIds" or "GetMonitoredLocalElementIds" or "GetMaterialIds" or "GetMaterialArea" or "GetMaterialVolume" => EmptyCollection,
            "GetExternalFileReference" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "This Element does not represent an external file."),
            _ => default(SampleValue?)
        };
    }
}
