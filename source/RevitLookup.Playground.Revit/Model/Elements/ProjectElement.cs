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

using Autodesk.Revit.DB.Mechanical;
using Bogus;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an element that the tree doesn't show, for example a phase or a view template.
/// </summary>
internal sealed class ProjectElement : SampleElement
{
    /// <summary>
    ///     The first ID of each kind. No other element of the model has these numbers.
    /// </summary>
    private const long InformationId = 1_901;

    private const long SunSettingsId = 1_951;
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
    private const long FirstSystemId = 2_951;
    private const long FirstAssetId = 100_000;
    private const long FirstGridLineId = 50_000_000;
    private const long FirstViewportId = 60_000_000;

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
    private static readonly string[] Systems = ["Supply Air 1", "Supply Air 2", "Supply Air 3", "Return Air 1", "Return Air 2", "Exhaust Air 1"];
    private readonly Func<ProjectElement, Element>? _createObject;

    private ProjectElement(SampleDocument document, int index, long id, string name, Func<ProjectElement, Element>? createObject) : base(document, SampleCategory.Hidden, index, id, name)
    {
        _createObject = createObject;
    }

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
    ///     Gets the number of the duct systems.
    /// </summary>
    public static int SystemCount => Systems.Length;

    /// <summary>
    ///     Gets the first type of the family, or <see langword="null" /> if the element is not a family.
    /// </summary>
    public SampleElement? FamilyType { get; private init; }

    /// <summary>
    ///     Gets the place of the view on the sheet, or <see langword="null" /> if the element is not a viewport.
    /// </summary>
    public SheetPlace? Place { get; private init; }

    /// <summary>
    ///     Returns the description of the project.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The description.</returns>
    public static ProjectElement GetInformation(SampleDocument document)
    {
        return Get(document, InformationId, 0, "Project Information", static element => new ProjectInfo(element));
    }

    /// <summary>
    ///     Returns the position of the sun in the plans.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The position of the sun.</returns>
    public static ProjectElement GetSunSettings(SampleDocument document)
    {
        return Get(document, SunSettingsId, 0, "<In-session, Lighting>", static element => new SunAndShadowSettings(element));
    }

    /// <summary>
    ///     Returns a system of ducts.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="SystemCount" />.</param>
    /// <returns>The system.</returns>
    public static ProjectElement GetSystem(SampleDocument document, int index)
    {
        return Get(document, FirstSystemId, index, Systems[index], static element => new MechanicalSystem(element));
    }

    /// <summary>
    ///     Returns a view on a sheet.
    /// </summary>
    /// <param name="place">The place of the view.</param>
    /// <param name="number">The position of the view in the sheet.</param>
    /// <returns>The viewport.</returns>
    public static ProjectElement GetViewport(SheetPlace place, int number)
    {
        var id = FirstViewportId + place.Sheet.Index * 100 + number;

        return place.Sheet.Document.GetProjectElement(id, () => new ProjectElement(place.Sheet.Document, number, id, place.View.Name, static element => new Viewport(element)) { Place = place });
    }

    /// <summary>
    ///     Returns a phase of the project.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position of the phase in <see cref="PhaseNames" />.</param>
    /// <returns>The phase.</returns>
    public static ProjectElement GetPhase(SampleDocument document, int index)
    {
        return Get(document, FirstPhaseId, index, PhaseNames[index], static element => new Phase(element));
    }

    /// <summary>
    ///     Returns a design option.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="DesignOptionCount" />.</param>
    /// <returns>The design option.</returns>
    public static ProjectElement GetDesignOption(SampleDocument document, int index)
    {
        return Get(document, FirstDesignOptionId, index, DesignOptions[index], static element => new DesignOption(element));
    }

    /// <summary>
    ///     Returns a group of model elements.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="GroupCount" />.</param>
    /// <returns>The group.</returns>
    public static ProjectElement GetGroup(SampleDocument document, int index)
    {
        return Get(document, FirstGroupId, index, Groups[index]);
    }

    /// <summary>
    ///     Returns a revision of the sheets.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="RevisionCount" />.</param>
    /// <returns>The revision.</returns>
    public static ProjectElement GetRevision(SampleDocument document, int index)
    {
        return Get(document, FirstRevisionId, index, $"Seq. {index + 1} - {Revisions[index]}");
    }

    /// <summary>
    ///     Returns a view template.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="ViewTemplateCount" />.</param>
    /// <returns>The view template.</returns>
    public static ProjectElement GetViewTemplate(SampleDocument document, int index)
    {
        return Get(document, FirstViewTemplateId, index, ViewTemplates[index]);
    }

    /// <summary>
    ///     Returns a text type of the schedules.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position: the title, the header, or the body.</param>
    /// <returns>The text type.</returns>
    public static ProjectElement GetTextType(SampleDocument document, int index)
    {
        return Get(document, FirstTextTypeId, index, TextTypes[index]);
    }

    /// <summary>
    ///     Returns a filter of the views.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="FilterCount" />.</param>
    /// <returns>The filter.</returns>
    public static ProjectElement GetFilter(SampleDocument document, int index)
    {
        return Get(document, FirstFilterId, index, Filters[index]);
    }

    /// <summary>
    ///     Returns a fill pattern of the materials.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="name">The name of the pattern.</param>
    /// <returns>The fill pattern.</returns>
    public static ProjectElement GetPattern(SampleDocument document, string name)
    {
        return Get(document, FirstPatternId, Patterns.IndexOf(name), name);
    }

    /// <summary>
    ///     Returns an assembly of structural elements.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The position from zero to <see cref="AssemblyCount" />.</param>
    /// <returns>The assembly.</returns>
    public static ProjectElement GetAssembly(SampleDocument document, int index)
    {
        return Get(document, FirstAssemblyId, index, Assemblies[index]);
    }

    /// <summary>
    ///     Returns an asset of a material.
    /// </summary>
    /// <param name="material">The material.</param>
    /// <param name="kind">The use of the asset, for example <c>Thermal</c>.</param>
    /// <returns>The asset with the name of the material.</returns>
    public static ProjectElement GetAsset(SampleElement material, string kind)
    {
        return Get(material.Document, FirstAssetId, material.Index * 10 + AssetKinds.IndexOf(kind), $"{material.Name} ({kind})");
    }

    /// <summary>
    ///     Returns a line between the panels of a curtain wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="number">The number of the line in the wall.</param>
    /// <returns>The line.</returns>
    public static ProjectElement GetGridLine(SampleElement wall, int number)
    {
        return Get(wall.Document, FirstGridLineId, wall.Index * 1000 + number, "Curtain Wall Grid");
    }

    /// <summary>
    ///     Returns the title block of a sheet.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="heightMillimeters">The height of the sheet.</param>
    /// <returns>The title block for the format of ISO 216.</returns>
    public static ProjectElement GetTitleBlock(SampleDocument document, double heightMillimeters)
    {
        var index = heightMillimeters switch
        {
            > 800 => 0,
            > 500 => 1,
            > 400 => 2,
            _ => 3
        };

        return Get(document, FirstTitleBlockId, index, TitleBlocks[index]);
    }

    /// <summary>
    ///     Returns the family of a type.
    /// </summary>
    /// <param name="elementType">The type.</param>
    /// <returns>The family. The types of one family return the same one.</returns>
    public static ProjectElement GetFamily(SampleElement elementType)
    {
        var name = FamilyNames.Get(elementType.Category, elementType.Name);
        var familyIndex = elementType.Category.TypeNames.Select(typeName => FamilyNames.Get(elementType.Category, typeName)).Distinct().Index().First(family => family.Item == name).Index;

        var categoryIndex = SampleCategory.All.Index().First(item => item.Item == elementType.Category).Index;
        var id = FirstFamilyId + categoryIndex * 100 + familyIndex;

        return elementType.Document.GetProjectElement(id, () => new ProjectElement(elementType.Document, familyIndex, id, name, static element => new Family(element)) { FamilyType = elementType });
    }

    /// <summary>
    ///     Returns the sketch of a wall or a floor.
    /// </summary>
    /// <param name="owner">The element with the sketch.</param>
    /// <returns>The sketch. Its ID follows the one of the element.</returns>
    public static ProjectElement GetSketch(SampleElement owner)
    {
        return Get(owner.Document, owner.Id + 1, 0, "Sketch");
    }

    /// <inheritdoc />
    public override Randomizer CreateRandom(string memberName)
    {
        return SampleRandom.Create($"{Id}/{memberName}");
    }

    /// <inheritdoc />
    protected override Element CreateObject()
    {
        return _createObject is null ? new Element(this) : _createObject.Invoke(this);
    }

    private static ProjectElement Get(SampleDocument document, long firstId, int index, string name, Func<ProjectElement, Element>? createObject = null)
    {
        return document.GetProjectElement(firstId + index, () => new ProjectElement(document, index, firstId + index, name, createObject));
    }
}
