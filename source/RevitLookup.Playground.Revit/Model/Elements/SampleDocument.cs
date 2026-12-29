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

using System.Collections.ObjectModel;
using System.Globalization;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an open document with the elements of an office building.
/// </summary>
internal sealed class SampleDocument : SampleObject
{
    /// <summary>
    ///     The path of the document in the active Revit.
    /// </summary>
    public const string RootKey = "Document";

    /// <summary>
    ///     The member of a link that returns its document.
    /// </summary>
    public const string LinkMember = "GetLinkDocument";

    private const long FirstElementId = 300_211;
    private const long ElementIdStep = 7;
    private const long CategoryIdStep = 25_000;
    private const long LargeCategoryIdStep = 1_000_000;
    private const long FirstTypeId = 6_000;
    private const long TypeIdStep = 100;

    private readonly SampleObject _application;
    private readonly long _categoryIdStep;
    private readonly Dictionary<string, List<SampleElement>> _elements = [];
    private readonly Dictionary<long, SampleElement> _elementsById;
    private readonly Dictionary<string, List<SampleElement>> _elementTypes = [];
    private readonly Dictionary<SampleElement, SampleDocument> _linkedDocuments = [];
    private readonly IReadOnlyList<SampleElement> _originalOpenings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleDocument" /> class.
    /// </summary>
    /// <param name="id">The identifier of the document, which no other document of the session has.</param>
    /// <param name="name">The name of the file, or the title of a document without a file.</param>
    /// <param name="size">The size of the model.</param>
    /// <param name="application">The application that opened the document.</param>
    /// <param name="link">The element of another document that links this one, or <see langword="null" /> if a person opened the document.</param>
    public SampleDocument(string id, string name, ModelSize size, SampleObject application, SampleElement? link = null) : base("Autodesk.Revit.DB.Document", name)
    {
        Id = id;
        Identity = id;
        Link = link;
        Key = link is null ? RootKey : $"{link.Key}.{LinkMember}()";
        _application = application;
        _categoryIdStep = size is ModelSize.Large ? LargeCategoryIdStep : CategoryIdStep;

        foreach (var (categoryIndex, category) in SampleCategory.All.Index())
        {
            var count = category.GetElementCount(size);
            if (count == 0)
            {
                continue;
            }

            var firstId = FirstElementId + categoryIndex * _categoryIdStep;

            _elements[category.Name] = Enumerable.Range(0, count).Select(index => CreateElement(category, index, firstId + index * ElementIdStep)).ToList();
            _elementTypes[category.Name] = category.TypeNames.Select(SampleElement (typeName, index) => new SampleElementType(this, category, index, FirstTypeId + categoryIndex * TypeIdStep + index, typeName)).ToList();
        }

        _elementsById = Elements.Concat(ElementTypes).ToDictionary(static element => element.Id);
        Walls = GetElements("Walls").OfType<SampleWall>().ToArray();
        _originalOpenings = [.. GetElements("Doors"), .. GetElements("Windows")];
        PanelCount = GetElements("Curtain Panels").Count;
    }

    /// <summary>
    ///     Gets the identifier of the document.
    /// </summary>
    public string Id { get; }

    /// <summary>
    ///     Gets the element of another document that links this one, or <see langword="null" /> if a person opened the document.
    /// </summary>
    public SampleElement? Link { get; }

    /// <summary>
    ///     Gets the document that a person opened.
    /// </summary>
    public SampleDocument Host => Link?.Document.Host ?? this;

    /// <summary>
    ///     Gets the link in <see cref="Host" /> that contains this document, or <see langword="null" /> if a person opened the document.
    /// </summary>
    public SampleElement? HostLink => Link?.Document.HostLink ?? Link;

    /// <summary>
    ///     Gets or sets the units of the project.
    /// </summary>
    /// <remarks>A linked document has the units of the document that a person opened.</remarks>
    public ProjectUnits Units
    {
        get => Link?.Document.Units ?? field;
        set;
    } = ProjectUnits.Metric;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit closed the document.
    /// </summary>
    public bool IsClosed { get; set; }

    /// <summary>
    ///     Gets the elements without their types.
    /// </summary>
    public IEnumerable<SampleElement> Elements => _elements.Values.SelectMany(static elements => elements);

    /// <summary>
    ///     Gets the types of the elements.
    /// </summary>
    public IEnumerable<SampleElement> ElementTypes => _elementTypes.Values.SelectMany(static elementTypes => elementTypes);

    /// <summary>
    ///     Gets the walls of the original model.
    /// </summary>
    public IReadOnlyList<SampleWall> Walls { get; }

    /// <summary>
    ///     Gets the walls of the original model that contain panels.
    /// </summary>
    public ReadOnlyCollection<SampleWall> CurtainWalls => field ??= Walls.Where(static wall => wall.Construction.Kind is ConstructionKind.Curtain).ToArray().AsReadOnly();

    /// <summary>
    ///     Gets the places of the doors and the windows in the walls.
    /// </summary>
    public WallOpenings Openings => field ??= new WallOpenings(Walls, [.. _originalOpenings.OfType<SampleFamilyInstance>().Where(static opening => opening.Name != OpeningLayout.SkylightType)]);

    /// <summary>
    ///     Gets the number of the panels in the original model.
    /// </summary>
    public int PanelCount { get; }

    /// <summary>
    ///     Gets the view that is active in the window of Revit.
    /// </summary>
    public SampleElement ActiveView => GetElements("Views")[0];

    /// <summary>
    ///     Selects the elements of a category without their types.
    /// </summary>
    /// <param name="category">The name of the category.</param>
    /// <returns>The elements.</returns>
    public IReadOnlyList<SampleElement> GetElements(string category)
    {
        return _elements.TryGetValue(category, out var elements) ? elements : [];
    }

    /// <summary>
    ///     Selects the types of a category.
    /// </summary>
    /// <param name="category">The name of the category.</param>
    /// <returns>The types.</returns>
    public IReadOnlyList<SampleElement> GetElementTypes(string category)
    {
        return _elementTypes.TryGetValue(category, out var elementTypes) ? elementTypes : [];
    }

    /// <summary>
    ///     Selects the doors and the windows of a wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The doors and the windows.</returns>
    public IEnumerable<SampleElement> GetOpenings(SampleElement wall)
    {
        return Openings.GetOpenings(wall).Where(static opening => !opening.IsDeleted);
    }

    /// <summary>
    ///     Selects the panels of a curtain wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The panels in the order of the cells, or an empty sequence for another wall.</returns>
    public IEnumerable<SampleElement> GetPanels(SampleWall wall)
    {
        return Enumerable
            .Range(0, CurtainPanelLayout.GetPanelCount(wall))
            .Select(cell => FindElement("Curtain Panels", CurtainPanelLayout.GetPanelIndex(wall, cell)))
            .OfType<SampleElement>();
    }

    /// <summary>
    ///     Finds an element by its category and its index.
    /// </summary>
    /// <param name="category">The name of the category.</param>
    /// <param name="index">The index of the element in the original model.</param>
    /// <returns>The element, or <see langword="null" /> if the document has none.</returns>
    public SampleElement? FindElement(string category, int index)
    {
        return FindElement(FirstElementId + SampleCategory.All.Index().First(item => item.Item.Name == category).Index * _categoryIdStep + index * ElementIdStep);
    }

    /// <summary>
    ///     Finds a type by its category and its index.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <param name="index">The index of the type in the category.</param>
    /// <returns>The type, or <see langword="null" /> if a person deleted it.</returns>
    public SampleElement? FindElementType(SampleCategory category, int index)
    {
        var elementTypes = GetElementTypes(category.Name);

        // Only a deletion moves a type from its place in the list
        return index < elementTypes.Count && elementTypes[index].Index == index ? elementTypes[index] : elementTypes.FirstOrDefault(elementType => elementType.Index == index);
    }

    /// <summary>
    ///     Finds a material by its name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The material, or <see langword="null" /> if the document has none.</returns>
    public SampleElement? FindMaterial(string name)
    {
        return GetElements("Materials").FirstOrDefault(material => material.Name == name);
    }

    /// <summary>
    ///     Finds the room that contains a point.
    /// </summary>
    /// <param name="level">The level of the room.</param>
    /// <param name="point">The point in the plan.</param>
    /// <returns>The room, or <see langword="null" /> if the point is outside the rooms.</returns>
    public SampleRoom? FindRoom(LevelLayout level, PlanPoint point)
    {
        return GetElements("Rooms").OfType<SampleRoom>().FirstOrDefault(room => room.Level == level && room.Solid.Section.Contains(point));
    }

    /// <summary>
    ///     Finds an element by its ID.
    /// </summary>
    /// <param name="id">The ID of the element.</param>
    /// <returns>The element, or <see langword="null" /> if the document has none.</returns>
    public SampleElement? FindElement(long id)
    {
        return _elementsById.GetValueOrDefault(id);
    }

    /// <summary>
    ///     Finds an element by the text of its ID or by its unique ID.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The element, or <see langword="null" /> if the document has none.</returns>
    public SampleElement? FindElement(string text)
    {
        return long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var id) ? FindElement(id) : _elementsById.Values.FirstOrDefault(element => element.UniqueId == text);
    }

    /// <summary>
    ///     Returns the document of a link.
    /// </summary>
    /// <param name="link">The element of this document.</param>
    /// <returns>The linked document. Its elements have the same IDs as other elements of this document.</returns>
    public SampleDocument GetLinkedDocument(SampleElement link)
    {
        if (!_linkedDocuments.TryGetValue(link, out var document))
        {
            document = new SampleDocument($"{Id}/{link.Id}", link.Name, ModelSize.Medium, _application, link);
            _linkedDocuments.Add(link, document);
        }

        return document;
    }

    /// <summary>
    ///     Finds this document or a document that it links.
    /// </summary>
    /// <param name="id">The identifier of the document.</param>
    /// <returns>The document, or <see langword="null" /> if no open document has the identifier.</returns>
    public SampleDocument? FindDocument(string id)
    {
        return id == Id ? this : _linkedDocuments.Values.Select(document => document.FindDocument(id)).FirstOrDefault(static document => document is not null);
    }

    /// <summary>
    ///     Deletes elements together with the elements that depend on them.
    /// </summary>
    /// <param name="elements">The elements.</param>
    /// <returns>The deleted elements.</returns>
    public IReadOnlyList<SampleElement> Delete(IReadOnlyCollection<SampleElement> elements)
    {
        var deletedElements = new List<SampleElement>();
        var remainingElements = new Stack<SampleElement>(elements);
        while (remainingElements.TryPop(out var element))
        {
            if (_elementsById.Remove(element.Id))
            {
                element.IsDeleted = true;
                deletedElements.Add(element);

                foreach (var dependent in element.GetDependents())
                {
                    remainingElements.Push(dependent);
                }
            }
        }

        foreach (var category in deletedElements.Select(static element => element.Category.Name).Distinct())
        {
            _elements[category].RemoveAll(static element => element.IsDeleted);
            _elementTypes[category].RemoveAll(static elementType => elementType.IsDeleted);
        }

        return deletedElements;
    }

    /// <summary>
    ///     Returns deleted elements to their places in the document.
    /// </summary>
    /// <param name="elements">The elements that <see cref="Delete" /> returned.</param>
    public void Restore(IReadOnlyCollection<SampleElement> elements)
    {
        foreach (var element in elements)
        {
            element.IsDeleted = false;
            _elementsById.Add(element.Id, element);

            var categoryElements = (element is SampleElementType ? _elementTypes : _elements)[element.Category.Name];
            var nextIndex = categoryElements.FindIndex(other => other.Index > element.Index);
            categoryElements.Insert(nextIndex < 0 ? categoryElements.Count : nextIndex, element);
        }
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Title" => Path.GetFileNameWithoutExtension(Name),
            "PathName" => Path.HasExtension(Name) ? File($@"C:\Projects\{Name}") : "",
            "Application" => _application,
            "ActiveView" => ActiveView,
            "ProjectInformation" => ProjectInformation.Create(this),
            "DisplayUnitSystem" => Enumeration(Units.DisplayUnitSystem),
            "CreationGUID" => StableHash.CreateGuid(Name),
            "IsValidObject" => true,
            "IsLinked" => Link is not null,
            "IsWorkshared" or "IsFamilyDocument" or "IsReadOnly" or "IsReadOnlyFile" or "IsModifiable" or "IsDetached" or "IsModified" or "IsModelInCloud" => false,
            "OwnerFamily" => NullObject,
            "FamilyManager" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The document is not a family document."),
            "FamilyCreate" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The document is not a family document."),
            _ => DocumentValues.Find(this, memberName)
        };
    }

    private SampleElement CreateElement(SampleCategory category, int index, long id)
    {
        return category.ElementClass switch
        {
            "Autodesk.Revit.DB.Wall" => new SampleWall(this, category, index, id),
            "Autodesk.Revit.DB.Architecture.Room" => new SampleRoom(this, category, index, id),
            "Autodesk.Revit.DB.Floor" => new SampleFloor(this, category, index, id),
            "Autodesk.Revit.DB.Mechanical.Duct" => new SampleDuct(this, category, index, id),
            "Autodesk.Revit.DB.FamilyInstance" or "Autodesk.Revit.DB.Panel" => new SampleFamilyInstance(this, category, index, id),
            _ => new SampleElement(this, category, index, id, category.ElementClass)
        };
    }
}
