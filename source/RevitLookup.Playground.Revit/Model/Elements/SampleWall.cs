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
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents a wall.
/// </summary>
/// <param name="document">The document that contains the wall.</param>
/// <param name="category">The category of the walls.</param>
/// <param name="index">The index of the wall.</param>
/// <param name="id">The ID of the wall.</param>
internal sealed class SampleWall(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    /// <summary>
    ///     The share of the walls whose sides a person exchanged.
    /// </summary>
    private const float FlippedShare = 0.15f;

    private static readonly string[] StructuralUsages = ["NonBearing", "Bearing", "Shear", "Combined"];

    /// <inheritdoc />
    /// <remarks>The panels of a curtain wall read the level of their wall.</remarks>
    public override LevelLayout? Level => field ??= base.Level;

    /// <summary>
    ///     Gets the structure of the type.
    /// </summary>
    public Construction Construction => WallConstructions.Find(Name)!;

    /// <summary>
    ///     Gets a value indicating whether the wall is a part of the facade.
    /// </summary>
    public bool IsExterior => !Name.StartsWith("Interior", StringComparison.Ordinal);

    /// <summary>
    ///     Gets a value indicating whether the wall is a part of the structure.
    /// </summary>
    public bool IsStructural => StructuralUsage > 0;

    /// <summary>
    ///     Gets the position of the structural usage in the list of Revit. The first one is a wall without a load.
    /// </summary>
    public int StructuralUsage => Construction.IsLoadBearing ? CreateRandom(nameof(StructuralUsage)).WeightedRandom([0, 1, 2, 3], [0.2f, 0.5f, 0.2f, 0.1f]) : 0;

    /// <summary>
    ///     Gets the stacked wall that contains the wall, or <see langword="null" /> if the wall is independent.
    /// </summary>
    public SampleWall? StackedOwner => WallConstructions.FindStackedOwner(Index) is { } ownerIndex ? Document.Walls[ownerIndex] : null;

    /// <summary>
    ///     Gets the lower and the upper member of a stacked wall, or an empty list for another wall.
    /// </summary>
    public IReadOnlyList<SampleWall> StackedMembers => Construction.Kind is ConstructionKind.Stacked ? [.. Document.Walls.Skip(Index + 1).Take(2).Where(static member => !member.IsDeleted)] : [];

    /// <summary>
    ///     Gets a value indicating whether the wall is an arc in the plan.
    /// </summary>
    public bool IsArc => Construction.Kind is ConstructionKind.Basic && StackedOwner is null && CreateRandom(nameof(IsArc)).Bool(0.12f);

    /// <summary>
    ///     Gets the angle between the wall and a vertical plane in radians. Only some straight exterior walls are inclined.
    /// </summary>
    public double SlantAngle
    {
        get
        {
            if (!IsExterior || IsArc || Construction.Kind is not ConstructionKind.Basic || StackedOwner is not null)
            {
                return 0;
            }

            var random = CreateRandom(nameof(SlantAngle));

            return double.DegreesToRadians(random.Int(3, 15)).OrDefault(random.Faker, 0.9f);
        }
    }

    /// <summary>
    ///     Gets a value indicating whether the sides of the wall are exchanged before the first change of the model.
    /// </summary>
    public bool IsOriginallyFlipped => StackedOwner?.IsOriginallyFlipped ?? CreateRandom("Flipped").Bool(FlippedShare);

    /// <summary>
    ///     Gets the level that limits the wall at the top, or <see langword="null" /> if the wall has its own height.
    /// </summary>
    public LevelLayout? TopLevel => StackedOwner is null && CreateRandom(nameof(TopLevel)).Bool(0.7f) ? BuildingLayout.FindNextLevel(Level!) : null;

    /// <summary>
    ///     Gets the height of the bottom above the ground.
    /// </summary>
    public double BaseMeters
    {
        get
        {
            if (StackedOwner is { } owner)
            {
                return IsLowerMember ? owner.BaseMeters : owner.SeamMeters;
            }

            var random = CreateRandom(nameof(BaseMeters));

            return Level!.ElevationMeters + (random.Int(-6, -1) * 0.05).OrDefault(random.Faker, 0.8f);
        }
    }

    /// <summary>
    ///     Gets the height of the top above the ground.
    /// </summary>
    /// <remarks>The International Building Code requires ceilings of 7 feet 6 inches.</remarks>
    public double TopMeters
    {
        get
        {
            if (StackedOwner is { } owner)
            {
                return IsLowerMember ? owner.SeamMeters : owner.TopMeters;
            }

            var random = CreateRandom(nameof(TopMeters));

            return TopLevel is { } topLevel
                ? topLevel.ElevationMeters + (random.Int(-12, -4) * 0.05).OrDefault(random.Faker, 0.5f)
                : Level!.ElevationMeters + random.Length(2.4, BuildingLayout.StoreyHeight);
        }
    }

    /// <summary>
    ///     Gets the length of the center line.
    /// </summary>
    public double LengthMillimeters => Geometry!.Axis!.Length * 1000;

    /// <summary>
    ///     Gets the height of the wall.
    /// </summary>
    public double HeightMillimeters => Geometry!.Box.Size.Z * 1000;

    /// <summary>
    ///     Gets the thickness of the wall.
    /// </summary>
    public double WidthMillimeters => WallStructure.GetWidth(Name);

    /// <inheritdoc />
    public override PreviewKind? PreviewKind => WallStructure.GetLayers(Name).Count > 0 ? Contracts.Inspection.Previews.PreviewKind.CompoundStructure : base.PreviewKind;

    private bool IsLowerMember => WallConstructions.FindStackedOwner(Index) == Index - 1;

    /// <summary>
    ///     Gets the height of the seam between the members of a stacked wall above the ground.
    /// </summary>
    private double SeamMeters => BaseMeters + CreateRandom(nameof(SeamMeters)).Length(0.9, 1.5);

    /// <inheritdoc />
    public override ObjectPreview? CreatePreview(ProjectUnits units)
    {
        return PreviewKind is Contracts.Inspection.Previews.PreviewKind.CompoundStructure ? WallStructure.CreatePreview(Document, Name, units) : null;
    }

    /// <summary>
    ///     Finds the element of the level that limits the wall at the top.
    /// </summary>
    /// <returns>The element, or <see langword="null" /> if the wall has its own height.</returns>
    public SampleElement? FindTopLevel()
    {
        return TopLevel is { } topLevel ? Document.GetElements("Levels").FirstOrDefault(level => level.Name == topLevel.Name) : null;
    }

    /// <inheritdoc />
    public override IEnumerable<SampleElement> GetDependents()
    {
        return [.. Document.GetOpenings(this), .. Document.GetPanels(this), .. StackedMembers];
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "WallType" => ElementType is { } elementType ? elementType : NullObject,
            "Width" => SampleQuantity.FromMillimeters(WidthMillimeters).InternalValue,
            "Orientation" => SampleGeometry.CreateDirection(Orientation),
            "Flipped" => IsOriginallyFlipped,
            "StructuralUsage" => Enumeration(StructuralUsages[StructuralUsage]),
            "CrossSection" => Enumeration(SlantAngle == 0 ? "Vertical" : "SingleSlanted"),
            "CurtainGrid" => Construction.Kind is ConstructionKind.Curtain ? CurtainGridValues.Create(this) : NullObject,
            "IsStackedWall" => Construction.Kind is ConstructionKind.Stacked,
            "IsStackedWallMember" => StackedOwner is not null,
            "StackedWallOwnerId" => StackedOwner is { } owner ? owner : InvalidElementId,
            "GetStackedWallMemberIds" => Collection(StackedMembers),
            "CanHaveProfileSketch" => CanHaveProfile,
            "SketchId" => CreateSketch(),
            "IsWallCrossSectionValid" => Variants("System.Boolean", ("SingleSlanted", FormatFlag(CanBeSlanted)), ("Vertical", "true"), ("Tapered", FormatFlag(CanBeSlanted && Construction.Layers.Count > 1))),
            "IsJoinAllowedAtEnd" => Variants("System.Boolean", ("Start", FormatFlag(IsJoinAllowed("Start"))), ("End", FormatFlag(IsJoinAllowed("End")))),
            "Location" => SampleGeometry.CreateLocation(this, Geometry!, CreateRandom("JoinType").WeightedRandom(["Abut", "Miter", "SquareOff"], [0.7f, 0.2f, 0.1f])),
            "FindInserts" => Collection(Document.GetOpenings(this).ToArray()),
            "GetHostWallId" => InvalidElementId,
            "GetValidWrappingLocationIndices" => Collection(Construction.Layers.Index().Where(static layer => layer.Item.WidthMillimeters > 0).Select(static layer => new SampleObject("System.Int32", $"{layer.Index}")).ToArray()),
            "GetSideFaces" => CreateSideFaces(),
            "GetBottomFaces" or "GetTopFaces" => new SampleFailure("Autodesk.Revit.Exceptions.ArgumentException", "The host object is not a roof, a floor, or a ceiling."),
            _ => base.GetValue(memberName)
        };
    }

    /// <summary>
    ///     Gets the direction from the interior side to the exterior side. The exterior side is at the left of the location line if the wall isn't flipped.
    /// </summary>
    private SpacePoint Orientation
    {
        get
        {
            var axis = Geometry!.Axis!;
            var direction = (axis.End - axis.Start).Normalize();
            var exterior = new SpacePoint(0, 0, 1).Cross(direction);

            return FindValue("Flipped") is true ? exterior * -1 : exterior;
        }
    }

    private bool CanHaveProfile => !IsArc && StackedOwner is null && Construction.Kind is not ConstructionKind.Stacked;

    private bool CanBeSlanted => !IsArc && Construction.Kind is ConstructionKind.Basic && StackedOwner is null;

    private bool IsJoinAllowed(string end)
    {
        return CreateRandom($"IsJoinAllowedAtEnd/{end}").Bool(0.93f);
    }

    /// <summary>
    ///     Creates the sketch of an edited profile. The other walls have none.
    /// </summary>
    private SampleValue CreateSketch()
    {
        return CanHaveProfile && CreateRandom("SketchId").Bool(0.12f) ? ProjectElement.CreateSketch(this) : InvalidElementId;
    }

    private static string FormatFlag(bool flag)
    {
        return flag ? "true" : "false";
    }

    private SampleCollection CreateSideFaces()
    {
        var faces = Geometry!.Solid!.SideFaces;

        return new SampleCollection(2, () => [SampleGeometry.CreateFace(this, faces[0]), SampleGeometry.CreateFace(this, faces[2])]) { Unit = "variants" };
    }
}
