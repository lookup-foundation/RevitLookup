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

using RevitLookup.Playground.Revit.Model.Building;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an instance of a loaded family.
/// </summary>
/// <param name="document">The document that contains the instance.</param>
/// <param name="category">The category of the instance.</param>
/// <param name="index">The index of the instance in the category.</param>
/// <param name="id">The ID of the instance.</param>
internal sealed class SampleFamilyInstance(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id)
{
    /// <summary>
    ///     Gets a value indicating whether the instance cuts an opening in a wall.
    /// </summary>
    public bool IsOpening => Category.Name is "Doors" or "Windows";

    /// <summary>
    ///     Gets a value indicating whether the instance is a panel of a curtain wall.
    /// </summary>
    public bool IsPanel => Category.Name == "Curtain Panels";

    /// <summary>
    ///     Gets a value indicating whether the instance is a column or a beam.
    /// </summary>
    public bool IsStructural => Category.Name.StartsWith("Structural", StringComparison.Ordinal);

    /// <summary>
    ///     Gets a value indicating whether the handle of a door or a window is on the other side.
    /// </summary>
    public bool IsHandFlipped => Read(IsOpening && CreateRandom("HandFlipped").Bool(0.4f));

    /// <summary>
    ///     Gets a value indicating whether a door or a window opens to the other side.
    /// </summary>
    public bool IsFacingFlipped => Read(IsOpening && CreateRandom("FacingFlipped").Bool(0.25f));

    /// <summary>
    ///     Gets the angle in the plan in radians.
    /// </summary>
    public double Angle => IsTurned ? (Geometry!.Angle + Math.PI) % Math.Tau : Geometry!.Angle;

    private bool IsTurned => Read(original: false);

    /// <inheritdoc />
    public override LevelLayout? Level => IsPanel ? CurtainPanelLayout.GetWall(this).Level : base.Level;

    /// <inheritdoc />
    /// <remarks>A door and a window have a mark, which schedules and drawings contain.</remarks>
    public override string Description => IsOpening && Mark is { Length: > 0 } mark ? mark : base.Description;

    /// <inheritdoc />
    public override string? OriginalMark => IsOpening ? $"{Index + 1}" : base.OriginalMark;

    /// <summary>
    ///     Finds the wall that contains the instance.
    /// </summary>
    /// <returns>The wall, or <see langword="null" /> if the instance has no host.</returns>
    public SampleWall? FindHost()
    {
        return IsPanel ? CurtainPanelLayout.GetWall(this) : Document.Openings.FindPart(this)?.Wall;
    }

    /// <summary>
    ///     Exchanges the sides of the instance.
    /// </summary>
    /// <param name="memberName">The name of the member that returns the side.</param>
    /// <returns><see langword="true" />, or <see langword="false" /> if the family has no other side.</returns>
    public bool Flip(string memberName)
    {
        if (IsOpening)
        {
            Set(memberName == nameof(IsHandFlipped) ? !IsHandFlipped : !IsFacingFlipped, memberName);
        }

        return IsOpening;
    }

    /// <summary>
    ///     Turns the instance by 180 degrees.
    /// </summary>
    /// <returns><see langword="true" />, or <see langword="false" /> if the host defines the direction of the instance.</returns>
    public bool Turn()
    {
        if (!IsOpening && !IsPanel)
        {
            Set(!IsTurned, nameof(IsTurned));
        }

        return !IsOpening && !IsPanel;
    }

    /// <inheritdoc />
    protected override Element CreateObject()
    {
        return IsPanel ? new Panel(this) : new FamilyInstance(this);
    }
}
