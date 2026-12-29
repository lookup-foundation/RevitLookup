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

using System.Runtime.CompilerServices;
using Bogus;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an element of the document.
/// </summary>
/// <param name="document">The document that contains the element.</param>
/// <param name="category">The category of the element.</param>
/// <param name="index">The index of the element in the category.</param>
/// <param name="id">The ID of the element.</param>
/// <param name="name">The name of the element, or <see langword="null" /> for the name that the category defines.</param>
internal class SampleElement(SampleDocument document, SampleCategory category, int index, long id, string? name = null)
{
    private Dictionary<string, object?>? _writtenValues;

    /// <summary>
    ///     Gets the object of the Revit API.
    /// </summary>
    /// <remarks>The first read creates the object.</remarks>
    public Element Object => field ??= CreateObject();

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
    ///     Gets the name before the first change.
    /// </summary>
    public string Name { get; } = name ?? category.CreateName?.Invoke(index) ?? category.TypeNames[category.GetTypeIndex(index)];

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

    /// <summary>
    ///     Gets the name after the changes, which is the name of the type for an element without its own name.
    /// </summary>
    public string DisplayName => Read(ElementType?.DisplayName ?? Name, nameof(Name));

    /// <summary>
    ///     Gets the name that Revit shows.
    /// </summary>
    /// <value>The type and the name of a view, or the name of another element.</value>
    public string Title => category.Identifier switch
    {
        BuiltInCategory.OST_Views => $"Floor Plan: {DisplayName}",
        BuiltInCategory.OST_Schedules => $"Schedule: {DisplayName}",
        BuiltInCategory.OST_Sheets => $"Sheet: {DisplayName}",
        _ => DisplayName
    };

    /// <summary>
    ///     Gets the text next to the name in the tree.
    /// </summary>
    public virtual string Description => $"{id}";

    /// <summary>
    ///     Gets the geometry, or <see langword="null" /> if the element has none.
    /// </summary>
    /// <remarks>The first read creates the geometry.</remarks>
    public ElementGeometry? Geometry => field ??= BuildingLayout.CreateGeometry(this);

    /// <summary>
    ///     Gets a value indicating whether Revit permits the deletion of the element.
    /// </summary>
    public bool CanBeDeleted => this != document.ActiveView && document.Link is null;

    /// <summary>
    ///     Gets the parameters in the order of their groups and their names.
    /// </summary>
    public IReadOnlyList<SampleParameter> Parameters => field ??= ElementParameters.Create(this);

    /// <summary>
    ///     Gets the mark, or <see langword="null" /> if the element has none.
    /// </summary>
    public string? Mark => Read(OriginalMark, SampleParameter.MarkKey);

    /// <summary>
    ///     Gets the mark before the first change, or <see langword="null" /> if the element has none.
    /// </summary>
    public virtual string? OriginalMark => IdentityValues.CreateMark(this);

    /// <summary>
    ///     Gets the type of the element, or <see langword="null" /> if the element has none.
    /// </summary>
    public SampleElement? ElementType => Read(OriginalType, nameof(ElementType));

    /// <summary>
    ///     Gets the type before the first change, or <see langword="null" /> if the element has none.
    /// </summary>
    protected virtual SampleElement? OriginalType => category.TypeNames.Count == 0 ? null : document.FindElementType(category, category.GetTypeIndex(index));

    /// <summary>
    ///     Selects the elements that the document deletes together with this one.
    /// </summary>
    /// <returns>The elements.</returns>
    public virtual IEnumerable<SampleElement> GetDependents()
    {
        return [];
    }

    /// <summary>
    ///     Creates the generator of a member.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The generator. The values don't depend on the order in which a client reads the members and the elements.</returns>
    public virtual Randomizer CreateRandom(string memberName)
    {
        return SampleRandom.Create($"{category.Name}/{index}/{memberName}");
    }

    /// <summary>
    ///     Finds the element of the level.
    /// </summary>
    /// <returns>The element, or <see langword="null" /> if the element belongs to no level.</returns>
    public SampleElement? FindLevel()
    {
        return Level is null ? null : document.GetElements("Levels").FirstOrDefault(level => level.Name == Level.Name);
    }

    /// <summary>
    ///     Selects the materials of the element.
    /// </summary>
    /// <returns>The materials.</returns>
    public IReadOnlyCollection<SampleElement> GetMaterials()
    {
        return [.. MaterialSelection.GetNames(this).Select(document.FindMaterial).OfType<SampleElement>()];
    }

    /// <summary>
    ///     Reads a value of the element that a person can change.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="original">The value before the first change.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The last written value, or <paramref name="original" />.</returns>
    public T Read<T>(T original, [CallerMemberName] string memberName = "")
    {
        return _writtenValues is not null && _writtenValues.TryGetValue(memberName, out var value) ? (T)value! : original;
    }

    /// <summary>
    ///     Reads a value during the time that Revit needs for the member.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="original">The value before the first change.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The last written value, or <paramref name="original" />.</returns>
    public T Get<T>(T original, [CallerMemberName] string memberName = "")
    {
        document.Session.Wait(memberName);

        return Read(original, memberName);
    }

    /// <summary>
    ///     Calculates a value during the time that Revit needs for the member.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="calculate">The function that returns the value.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value.</returns>
    public T Wait<T>(Func<T> calculate, [CallerMemberName] string memberName = "")
    {
        document.Session.Wait(memberName);

        return calculate.Invoke();
    }

    /// <summary>
    ///     Writes a value in the open transaction of the document.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="memberName">The name of the member.</param>
    public void Set<T>(T value, [CallerMemberName] string memberName = "")
    {
        var writtenValues = _writtenValues ??= [];
        var hasPreviousValue = writtenValues.TryGetValue(memberName, out var previousValue);

        document.GetChanges().Modify(this, memberName, () =>
        {
            if (hasPreviousValue)
            {
                writtenValues[memberName] = previousValue;
            }
            else
            {
                writtenValues.Remove(memberName);
            }
        });
        writtenValues[memberName] = value;
    }

    /// <summary>
    ///     Creates the object of the Revit API.
    /// </summary>
    /// <returns>The object.</returns>
    protected virtual Element CreateObject()
    {
        return category.Identifier switch
        {
            BuiltInCategory.OST_Grids => new Grid(this),
            BuiltInCategory.OST_Levels => new Level(this),
            BuiltInCategory.OST_Materials => new Material(this),
            BuiltInCategory.OST_RvtLinks => new RevitLinkInstance(this),
            BuiltInCategory.OST_Schedules => new ViewSchedule(this),
            BuiltInCategory.OST_Sheets => new ViewSheet(this),
            BuiltInCategory.OST_Views => new ViewPlan(this),
            _ => new Element(this)
        };
    }
}
