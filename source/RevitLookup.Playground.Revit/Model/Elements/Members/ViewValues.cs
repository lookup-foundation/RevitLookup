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

using Bogus;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a plan, a sheet, and a schedule.
/// </summary>
internal static class ViewValues
{
    /// <summary>
    ///     The scales of the plans.
    /// </summary>
    private static readonly int[] Scales = [50, 100, 200];

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="view">The plan, the sheet, or the schedule.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleElement view, string memberName)
    {
        return view.Category.Name switch
        {
            "Views" => FindPlanValue(view, memberName),
            "Sheets" => FindSheetValue(view, memberName),
            _ => FindScheduleValue(view, memberName)
        } ?? FindCommonValue(view, memberName);
    }

    private static SampleValue? FindCommonValue(SampleElement view, string memberName)
    {
        var isPlan = view.Category.Name == "Views";

        return memberName switch
        {
            // Only a plan has a scale. The other views have the scale 1:1
            "Scale" => isPlan ? GetScale(view) : 1,
            "CanBePrinted" => view.Category.Name != "Schedules",
            "AreGraphicsOverridesAllowed" or "HasDetailLevel" or "CanModifyDetailLevel" or "HasDisplayStyle" or "CanModifyDisplayStyle" or "HasViewDiscipline" or "CanModifyViewDiscipline" or "AllowsAnalysisDisplay" or "HasViewTransforms" => isPlan,
            "CanUseTemporaryVisibilityModes" or "CanEnableTemporaryViewPropertiesMode" or "SupportsRevealConstraints" or "IsViewValidForTemplateCreation" => isPlan,
            "CanUseDepthCueing" => false,
            "DetailLevel" => Enumeration(isPlan ? GetDetailLevel(view) : "Undefined"),
            "Discipline" => Enumeration(isPlan ? view.CreateRandom(memberName).WeightedRandom(["Architectural", "Coordination", "Mechanical", "Structural"], [0.65f, 0.15f, 0.1f, 0.1f]) : "Coordination"),
            "DisplayStyle" => Enumeration(isPlan ? view.CreateRandom(memberName).WeightedRandom(["HLR", "Wireframe", "ShadingWithEdges", "FlatColors", "Textures"], [0.65f, 0.1f, 0.1f, 0.1f, 0.05f]) : "Undefined"),
            "PartsVisibility" => Enumeration(isPlan ? view.CreateRandom(memberName).WeightedRandom(["ShowOriginalOnly", "ShowPartsOnly", "ShowPartsAndOriginal"], [0.85f, 0.1f, 0.05f]) : "Unset"),
            "GetWorksharingDisplayMode" => Enumeration("Off"),
            "ViewTemplateId" => ElementId(isPlan ? FindTemplate(view) : null),
            "IsTemplate" or "IsAssemblyView" or "IsCallout" or "RevealConstraintsMode" or "AreCoordinationModelHandlesHidden" => false,
            "CropBoxActive" => isPlan && IsCropped(view),
            "CropBoxVisible" => isPlan && IsCropped(view) && view.CreateRandom(memberName).Bool(0.4f),
            "CropBox" => isPlan ? CreateCropBox(view) : NullObject,
            "AreAnnotationCategoriesHidden" or "AreModelCategoriesHidden" => false,
            "AreAnalyticalModelCategoriesHidden" => !isPlan || view.CreateRandom(memberName).Bool(0.9f),
            "AreImportCategoriesHidden" or "ArePointCloudsHidden" => isPlan && view.CreateRandom(memberName).Bool(0.2f),
            "IsTemporaryHideIsolateActive" or "IsTemporaryViewPropertiesModeEnabled" => isPlan && view.CreateRandom(memberName).Bool(0.06f),
            "GetTemporaryViewPropertiesName" => "",
            "GetFilters" or "GetOrderedFilters" => isPlan ? Collection(FindFilters(view)) : EmptyCollection,
            "SunlightIntensity" => view.CreateRandom(memberName).Int(20, 80),
            "ShadowIntensity" => view.CreateRandom(memberName).Int(20, 80),
            "Origin" => SampleGeometry.CreatePoint(new SpacePoint(0, 0, isPlan ? GetLevel(view).ElevationMeters : 0)),
            "RightDirection" => Vector(1, 0, 0),
            "UpDirection" => Vector(0, 1, 0),
            "ViewDirection" => Vector(0, 0, 1),
            "GenLevel" => Object(isPlan ? FindLevel(view, GetLevel(view)) : null),
            "SketchPlane" => isPlan ? new SampleObject("Autodesk.Revit.DB.SketchPlane", GetLevel(view).Name) : NullObject,
            "SunAndShadowSettings" => isPlan ? new SampleObject("Autodesk.Revit.DB.SunAndShadowSettings", "<In-session, Lighting>") : NullObject,
            "GetPlacementOnSheetStatus" => Enumeration(isPlan ? SheetLayout.FindSheetIndex(view.Index) is null ? "NotPlaced" : "CompletelyPlaced" : "NotApplicable"),
            _ => default(SampleValue?)
        };
    }

    private static SampleValue? FindPlanValue(SampleElement plan, string memberName)
    {
        return memberName switch
        {
            "GetViewRange" => new SampleObject("Autodesk.Revit.DB.PlanViewRange", "PlanViewRange"),
            "GetUnderlayBaseLevel" => ElementId(FindUnderlay(plan) is { } underlay ? FindLevel(plan, underlay) : null),
            "GetUnderlayTopLevel" => ElementId(FindUnderlay(plan) is { } underlay && BuildingLayout.FindNextLevel(underlay) is { } top ? FindLevel(plan, top) : null),
            "GetUnderlayOrientation" => Enumeration(plan.CreateRandom(memberName).Bool(0.8f) ? "LookingDown" : "LookingUp"),
            // Only an area plan has a scheme
            "AreaScheme" => NullObject,
            _ => default(SampleValue?)
        };
    }

    private static SampleValue? FindSheetValue(SampleElement sheet, string memberName)
    {
        var document = sheet.Document;

        return memberName switch
        {
            "GetAllRevisionIds" or "GetAdditionalRevisionIds" => Collection([.. Enumerable.Range(0, GetRevisionCount(sheet)).Select(index => ProjectElement.CreateRevision(document, index))]),
            "GetCurrentRevision" => ElementId(GetRevisionCount(sheet) is var count and > 0 ? ProjectElement.CreateRevision(document, count - 1) : null),
            "GetAllRevisionCloudIds" => EmptyCollection,
            "SheetTitleBlockId" => ProjectElement.CreateTitleBlock(document, SheetLayout.GetFormat(sheet).Height),
            // A placeholder contains no views
            "IsPlaceholder" => false,
            "SheetCollectionId" => InvalidElementId,
            _ => default(SampleValue?)
        };
    }

    private static SampleValue? FindScheduleValue(SampleElement schedule, string memberName)
    {
        return memberName switch
        {
            "Definition" => new SampleObject("Autodesk.Revit.DB.ScheduleDefinition", "ScheduleDefinition") { Description = schedule.Name },
            "GetTableData" => new SampleObject("Autodesk.Revit.DB.TableData", "TableData"),
            "EmbeddedDefinition" => NullObject,
            "IsSplit" => GetSegmentCount(schedule) > 1,
            "GetSegmentCount" => GetSegmentCount(schedule),
            "HasStripedRows" => schedule.CreateRandom("HasStripedRows").Bool(0.35f),
            "UseStripedRowsOnSheets" => schedule.CreateRandom("HasStripedRows").Bool(0.35f) && schedule.CreateRandom(memberName).Bool(),
            "HasImageField" => schedule.Name.StartsWith("Furniture", StringComparison.Ordinal),
            "IsDataOutOfDate" => schedule.CreateRandom(memberName).Bool(0.1f),
            "IsInternalKeynoteSchedule" or "IsTitleblockRevisionSchedule" => false,
            "KeyScheduleParameterName" => "",
            "RowHeightOverride" => Enumeration("None"),
            // The height of a row of the body text with its margins
            "RowHeight" => SampleQuantity.FromMillimeters(schedule.CreateRandom(memberName).Int(4, 8)).InternalValue,
            "ImageRowHeight" => SampleQuantity.FromMillimeters(25.4).InternalValue,
            "MinimumColumnWidth" or "MinimumRowHeight" => 1,
            "MaximumColumnWidth" or "MaximumRowHeight" or "MaximumGridWidth" => 1000,
            "TitleTextTypeId" => ProjectElement.CreateTextType(schedule.Document, 0),
            "HeaderTextTypeId" => ProjectElement.CreateTextType(schedule.Document, 1),
            "BodyTextTypeId" => ProjectElement.CreateTextType(schedule.Document, 2),
            _ => null
        };
    }

    private static int GetScale(SampleElement plan)
    {
        return plan.CreateRandom("Scale").WeightedRandom(Scales, [0.25f, 0.6f, 0.15f]);
    }

    /// <summary>
    ///     Returns the detail level that suits the scale.
    /// </summary>
    private static string GetDetailLevel(SampleElement plan)
    {
        return GetScale(plan) switch
        {
            <= 50 => "Fine",
            <= 100 => "Medium",
            _ => "Coarse"
        };
    }

    private static LevelLayout GetLevel(SampleElement plan)
    {
        return BuildingLayout.Levels[plan.Index % BuildingLayout.Levels.Count];
    }

    private static SampleElement? FindLevel(SampleElement plan, LevelLayout level)
    {
        return plan.Document.GetElements("Levels").FirstOrDefault(element => element.Name == level.Name);
    }

    private static LevelLayout? FindUnderlay(SampleElement plan)
    {
        var random = plan.CreateRandom("GetUnderlayBaseLevel");

        return random.ArrayElement(BuildingLayout.Levels.ToArray()).OrNull(random.Faker, 0.6f);
    }

    private static ProjectElement? FindTemplate(SampleElement plan)
    {
        var random = plan.CreateRandom("ViewTemplateId");

        return ProjectElement.CreateViewTemplate(plan.Document, random.Int(0, ProjectElement.ViewTemplateCount - 1)).OrNull(random.Faker, 0.4f);
    }

    private static IReadOnlyList<SampleObject> FindFilters(SampleElement plan)
    {
        var random = plan.CreateRandom("GetFilters");

        return [.. Enumerable.Range(0, ProjectElement.FilterCount).Where(_ => random.Bool(0.2f)).Select(index => ProjectElement.CreateFilter(plan.Document, index))];
    }

    private static bool IsCropped(SampleElement plan)
    {
        return plan.CreateRandom("CropBoxActive").Bool(0.4f);
    }

    /// <summary>
    ///     Creates the box around the building and its wing with a margin for the dimensions.
    /// </summary>
    private static SampleObject CreateCropBox(SampleElement plan)
    {
        var random = plan.CreateRandom("CropBox");
        var elevation = GetLevel(plan).ElevationMeters;
        var wing = BuildingPart.Wing;
        var east = wing.Motion.Apply(new PlanPoint(wing.Width, 0)).X;
        var north = Math.Max(BuildingLayout.Depth, wing.Motion.Apply(new PlanPoint(wing.Width, wing.Depth)).Y);
        var minimum = new SpacePoint(-random.Length(2, 6), -random.Length(2, 6), elevation);
        var maximum = new SpacePoint(east + random.Length(2, 6), north + random.Length(2, 6), elevation + BuildingLayout.StoreyHeight);

        return SampleGeometry.CreateBox("CropBox", new ElementBox(minimum, maximum));
    }

    private static int GetRevisionCount(SampleElement sheet)
    {
        return sheet.CreateRandom("GetAllRevisionIds").Int(0, ProjectElement.RevisionCount);
    }

    private static int GetSegmentCount(SampleElement schedule)
    {
        var random = schedule.CreateRandom("GetSegmentCount");

        return random.Int(2, 3).OrDefault(random.Faker, 0.85f, 1);
    }
}
