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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Model.Building;
using RevitLookup.Playground.Model.Geometry;
using RevitLookup.Playground.Model.Units;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents an element of the document.
/// </summary>
/// <param name="document">The document that contains the element.</param>
/// <param name="category">The category of the element.</param>
/// <param name="index">The index of the element in the category.</param>
/// <param name="id">The ID of the element.</param>
/// <param name="type">The full name of the class.</param>
/// <param name="name">The name of the element, or <see langword="null" /> for the name that the category defines.</param>
internal class SampleElement(SampleDocument document, SampleCategory category, int index, long id, string type, string? name = null) : SampleObject(type, name ?? category.CreateName?.Invoke(index) ?? category.TypeNames[category.GetTypeIndex(index)])
{
    /// <summary>
    ///     The identifier of the command that deletes the element.
    /// </summary>
    public const string DeleteActionId = "delete";

    private IReadOnlyList<SampleParameter>? _parameters;

    private static readonly string[] MaterialColors = ["#AA5C46", "#979792", "#E4E2DC", "#7E8A94", "#ECC878", "#96C3D2", "#B2B0AA", "#C4A070"];

    /// <summary>
    ///     Gets the document that contains the element.
    /// </summary>
    public SampleDocument Document => document;

    /// <summary>
    ///     Gets the category of the element.
    /// </summary>
    public SampleCategory Category => category;

    /// <summary>
    ///     Gets the index of the element in the category.
    /// </summary>
    public int Index => index;

    /// <summary>
    ///     Gets the ID of the element.
    /// </summary>
    public long Id => id;

    /// <summary>
    ///     Gets the GUID with the ID of the element, which doesn't change in the copies of the model.
    /// </summary>
    public string UniqueId => $"{StableHash.CreateGuid($"{id}")}-{id:x8}";

    /// <summary>
    ///     Gets the GUID of the element in an IFC file.
    /// </summary>
    public string IfcGuid => StableHash.CreateIfcGuid($"{id}");

    /// <summary>
    ///     Gets the level of the element, or <see langword="null" /> if the element belongs to none.
    /// </summary>
    public virtual LevelLayout? Level => category.HasLevel ? BuildingLayout.Levels[BuildingLayout.GetLevelIndex(category, index)] : null;

    /// <summary>
    ///     Gets or sets a value indicating whether the document doesn't contain the element.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <inheritdoc />
    public override string Key => document.Link is null ? $"{id}" : $"{document.Key}.{id}";

    /// <inheritdoc />
    /// <value>The type and the name of a view, or the name of another element.</value>
    public override string Title => category.Name switch
    {
        "Views" => $"Floor Plan: {Name}",
        "Schedules" => $"Schedule: {Name}",
        "Sheets" => $"Sheet: {Name}",
        _ => Name
    };

    /// <inheritdoc />
    public override string Text => $"{Title}, ID{id}";

    /// <inheritdoc />
    public override string Description => $"{id}";

    /// <summary>
    ///     Gets the geometry, or <see langword="null" /> if the element has none.
    /// </summary>
    /// <remarks>The first read creates the geometry.</remarks>
    public ElementGeometry? Geometry => field ??= BuildingLayout.CreateGeometry(this);

    /// <inheritdoc />
    /// <remarks>The shape of an element is the box around it.</remarks>
    public override SampleShape? Shape => Geometry is { } geometry ? SampleShape.Create(geometry.Box) : null;

    /// <inheritdoc />
    public override IReadOnlyList<ObjectAction> Actions => [new ObjectAction { Id = DeleteActionId, Name = "Delete", Shortcut = "Delete", CanExecute = CanBeDeleted, ChangesModel = true }];

    /// <summary>
    ///     Gets a value indicating whether Revit permits the deletion of the element.
    /// </summary>
    public bool CanBeDeleted => this != document.ActiveView && document.Link is null;

    /// <inheritdoc />
    public override PreviewKind? PreviewKind => category.Name switch
    {
        "Materials" => Contracts.Inspection.Previews.PreviewKind.Color,
        "Sheets" => Contracts.Inspection.Previews.PreviewKind.Sheet,
        _ => BuildingLayout.HasGeometry(this) ? Contracts.Inspection.Previews.PreviewKind.Shape : null
    };

    /// <summary>
    ///     Gets the parameters in the order of their groups and their names.
    /// </summary>
    public IReadOnlyList<SampleParameter> Parameters => _parameters ??= ElementParameters.Create(this);

    /// <summary>
    ///     Gets the mark, or <see langword="null" /> if the element has none.
    /// </summary>
    /// <remarks>Before the first read of the parameters, the mark is <see cref="OriginalMark" />. A row of the tree creates no parameters.</remarks>
    public string? Mark => _parameters is null ? OriginalMark : _parameters.FirstOrDefault(static parameter => parameter.Name == SampleParameter.MarkName)?.ValueText;

    /// <summary>
    ///     Gets the mark before the first change, or <see langword="null" /> if the element has none.
    /// </summary>
    public virtual string? OriginalMark => null;

    /// <summary>
    ///     Gets the type of the element, or <see langword="null" /> if the element has none.
    /// </summary>
    public virtual SampleElement? ElementType => document.GetElementTypes(category.Name).FirstOrDefault(elementType => elementType.Index == category.GetTypeIndex(index));

    /// <inheritdoc />
    public override ObjectPreview? CreatePreview(ProjectUnits units)
    {
        return category.Name switch
        {
            "Materials" => new ColorPreview { Color = MaterialColor },
            "Sheets" => SheetLayout.CreatePreview(this, units),
            _ => null
        };
    }

    /// <summary>
    ///     Selects the elements that the document deletes together with this one.
    /// </summary>
    /// <returns>The elements.</returns>
    public virtual IEnumerable<SampleElement> GetDependents()
    {
        return [];
    }

    /// <summary>
    ///     Finds the element of the level.
    /// </summary>
    /// <returns>The element, or <see langword="null" /> if the element belongs to no level.</returns>
    public SampleElement? FindLevel()
    {
        return Level is null ? null : document.GetElements("Levels").FirstOrDefault(level => level.Name == Level.Name);
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Id" => new SampleObject("Autodesk.Revit.DB.ElementId", $"{id}") { Values = GetIdentifierValue },
            "Name" => Name,
            "UniqueId" => UniqueId,
            "VersionGuid" or "ExportId" => StableHash.CreateGuid($"{id}:{memberName}"),
            "Category" => category.CreateObject(document),
            "Document" => document,
            "LevelId" => FindLevel() is { } level ? level : InvalidElementId,
            "CreatedPhaseId" when category.HasLevel => new SampleObject("Autodesk.Revit.DB.Phase", "New Construction"),
            "GetTypeId" => ElementType is { } elementType ? elementType : InvalidElementId,
            "WorksetId" => new SampleObject("Autodesk.Revit.DB.WorksetId", "0"),
            SampleDocument.LinkMember when category.Name == "RVT Links" => document.GetLinkedDocument(this),
            "Pinned" => category.Name is "Grids" or "Levels" or "RVT Links",
            "IsValidObject" or "IsModifiable" or "ArePhasesModifiable" or "IsCategorySupportedByElementIntersectsFilter" or "IsSupportedByElementIntersectsFilter" => true,
            "CanBeDeleted" => CanBeDeleted,
            "GetPhaseStatus" => Variants("Autodesk.Revit.DB.ElementOnPhaseStatus", ("Existing", "Future"), ("New Construction", "New")),
            "CanBeHidden" => Variants("System.Boolean", ("Level 1", "true"), ("Level 2", "true")),
            "IsHidden" => Variants("System.Boolean", ("Level 1", "false"), ("Level 2", "false")),
            "IsPhaseCreatedValid" or "IsCreatedPhaseOrderValid" => Variants("System.Boolean", ("Existing", "true"), ("New Construction", "true")),
            "IsPhaseDemolishedValid" or "IsDemolishedPhaseOrderValid" => Variants("System.Boolean", ("Existing", "false"), ("New Construction", "false")),
            "Parameters" or "ParametersMap" => Collection(Parameters),
            "GetOrderedParameters" => Collection(Parameters.Where(static parameter => !parameter.IsReadOnly).ToArray()),
            "EvaluateAllParameterValues" => new SampleCollection(Parameters.Count, () => Parameters.Select(static parameter => new SampleObject("Autodesk.Revit.DB.EvaluatedParameter", parameter.Name) { Description = parameter.Description })),
            "GetDependentElements" => Collection(GetDependents().Prepend(this).ToArray()),
            "GetMaterialIds" => Variants("System.Collections.Generic.ICollection`1[Autodesk.Revit.DB.ElementId]", ("Paint materials", "0 items"), ("Geometry and compound structure materials", $"{GetMaterials().Count} items")),
            "GetAllPlacedViews" when category.Name == "Sheets" => Collection(SheetLayout.GetViews(this)),
            "GetAllViewports" when category.Name == "Sheets" => Collection(SheetLayout.GetViews(this).Select(static view => new SampleObject("Autodesk.Revit.DB.Viewport", view.Name)).ToArray()),
            "GetMaterialArea" or "GetMaterialVolume" => Collection(GetMaterials()),
            "GetExternalFileReference" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "This Element does not represent an external file."),
            "GetCheckoutStatus" => Enumeration("NotOwned"),
            "GetModelUpdatesStatus" => Enumeration("CurrentWithCentral"),
            "Color" when category.Name == "Materials" => Color(MaterialColor),
            "Transparency" when category.Name == "Materials" => Name.StartsWith("Glass", StringComparison.Ordinal) ? 75 : 0,
            "MaterialClass" => Name.Split(',', ' ')[0],
            "Elevation" or "ProjectElevation" when category.Name == "Levels" => SampleGeometry.ToFeet(BuildingLayout.Levels[index].ElevationMeters),
            "SheetNumber" => $"A{100 + index}",
            "Title" => Title,
            "Scale" => 100,
            "ViewType" => Enumeration(category.Name switch
            {
                "Views" => "FloorPlan",
                "Schedules" => "Schedule",
                _ => "DrawingSheet"
            }),
            "Location" => Geometry is { } geometry ? SampleGeometry.CreateLocation(geometry) : default(SampleValue?),
            "BoundingBox" => Geometry is { } geometry ? new SampleCollection(2, () => [SampleGeometry.CreateBox("Model", geometry.Box), SampleGeometry.CreateBox("Active view", geometry.Box)]) { Unit = "variants" } : default(SampleValue?),
            "Geometry" => Geometry?.Solid is { } solid ? SampleGeometry.CreateGeometry(solid) : default(SampleValue?),
            "Curve" or "IsCurved" when category.Name == "Grids" && Geometry?.Axis is { } axis => memberName == "Curve" ? SampleGeometry.CreateCurve(axis) : axis.Circle is not null,
            _ => null
        };
    }

    /// <summary>
    ///     Selects the materials of the element.
    /// </summary>
    /// <returns>The materials.</returns>
    protected virtual IReadOnlyCollection<SampleElement> GetMaterials()
    {
        return [];
    }

    private string MaterialColor => MaterialColors[index % MaterialColors.Length];

    private SampleValue? GetIdentifierValue(string memberName)
    {
        return memberName switch
        {
            "Value" or "IntegerValue" => id,
            _ => null
        };
    }
}
