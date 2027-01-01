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
using Autodesk.Revit.Exceptions;
using Bogus;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Events;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Registries;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Units;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace RevitLookup.Playground.Revit.Model.Documents;

/// <summary>
///     Represents an open document with the elements of an office building.
/// </summary>
internal sealed class SampleDocument
{
    private const long FirstElementId = 300_211;
    private const long ElementIdStep = 7;
    private const long CategoryIdStep = 25_000;
    private const long LargeCategoryIdStep = 1_000_000;
    private const long FirstTypeId = 6_000;
    private const long TypeIdStep = 100;

    private readonly long _categoryIdStep;
    private readonly Dictionary<string, List<SampleElement>> _elements = [];
    private readonly Dictionary<long, SampleElement> _elementsById;
    private readonly Dictionary<string, List<SampleElement>> _elementTypes = [];
    private readonly Dictionary<SampleElement, SampleDocument> _linkedDocuments = [];
    private readonly IReadOnlyList<SampleElement> _originalOpenings;
    private readonly Dictionary<long, ProjectElement> _projectElements = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleDocument" /> class.
    /// </summary>
    /// <param name="id">The identifier of the document, which no other document of the session has.</param>
    /// <param name="project">The name, the size, and the variant of the model.</param>
    /// <param name="session">The Revit that opened the document.</param>
    /// <param name="link">The element of another document that links this one, or <see langword="null" /> if a person opened the document.</param>
    public SampleDocument(string id, SampleProject project, SampleSession session, SampleElement? link = null)
    {
        Id = id;
        Project = project;
        Session = session;
        Link = link;
        _categoryIdStep = project.Size is ModelSize.Large ? LargeCategoryIdStep : CategoryIdStep;

        foreach (var (categoryIndex, category) in SampleCategory.All.Index())
        {
            var count = category.GetElementCount(project.Size);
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
    ///     Gets the name, the size, and the variant of the model.
    /// </summary>
    public SampleProject Project { get; }

    /// <summary>
    ///     Gets the name of the file, or the title of a document without a file.
    /// </summary>
    public string Name => Project.Name;

    /// <summary>
    ///     Gets the Revit that opened the document.
    /// </summary>
    public SampleSession Session { get; }

    /// <summary>
    ///     Gets the handlers of the events of the document.
    /// </summary>
    public EventHandlers Handlers { get; } = new();

    /// <summary>
    ///     Gets the object of the Revit API.
    /// </summary>
    public Document Object => field ??= new Document(this);

    /// <summary>
    ///     Gets or sets the open transaction, or <see langword="null" /> if a person can't change the model.
    /// </summary>
    public SampleTransaction? OpenTransaction { get; set; }

    /// <summary>
    ///     Gets the transactions that a person can undo, in the order of their end.
    /// </summary>
    public List<ModelTransaction> Transactions { get; } = [];

    /// <summary>
    ///     Gets or sets the selected objects.
    /// </summary>
    public IReadOnlyList<Reference> Selection { get; set; } = [];

    /// <summary>
    ///     Gets a value indicating whether the document is open.
    /// </summary>
    public bool IsValid => !Host.IsClosed;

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
        return _elementsById.GetValueOrDefault(id) ?? _projectElements.GetValueOrDefault(id);
    }

    /// <summary>
    ///     Finds an element by its unique ID.
    /// </summary>
    /// <param name="uniqueId">The unique ID.</param>
    /// <returns>The element, or <see langword="null" /> if the document has none.</returns>
    public SampleElement? FindElement(string uniqueId)
    {
        return _elementsById.Values.FirstOrDefault(element => element.UniqueId == uniqueId);
    }

    /// <summary>
    ///     Returns the only object of a project element.
    /// </summary>
    /// <param name="id">The ID of the element.</param>
    /// <param name="create">The function that creates the element at the first call.</param>
    /// <returns>The element.</returns>
    public ProjectElement GetProjectElement(long id, Func<ProjectElement> create)
    {
        if (!_projectElements.TryGetValue(id, out var element))
        {
            _projectElements[id] = element = create.Invoke();
        }

        return element;
    }

    /// <summary>
    ///     Creates a generator for the values of the variant.
    /// </summary>
    /// <param name="stream">The name of the object that the generator varies.</param>
    /// <returns>The generator. The first variant has the values of <see cref="SampleRandom.Create" />.</returns>
    public Randomizer CreateRandom(string stream)
    {
        return SampleRandom.Create(Project.Variant == 1 ? stream : $"{Project.Variant}/{stream}");
    }

    /// <summary>
    ///     Finds a category of Revit.
    /// </summary>
    /// <param name="identifier">The identifier of the category.</param>
    /// <returns>The category, or <see langword="null" /> if the documents have no category with this identifier.</returns>
    public Category? FindCategory(BuiltInCategory identifier)
    {
        var category = SampleCategory.All.FirstOrDefault(category => category.Identifier == identifier) ?? (ApiIdentifiers.FindLabel(identifier) is { } label ? new SampleCategory(label, identifier, 0) : null);

        return category is null ? null : new Category(this, category);
    }

    /// <summary>
    ///     Returns the open transaction for a change of the model.
    /// </summary>
    /// <returns>The transaction.</returns>
    /// <exception cref="ModificationOutsideTransactionException">The document has no open transaction.</exception>
    public SampleTransaction GetChanges()
    {
        return OpenTransaction ?? throw new ModificationOutsideTransactionException("Attempt to modify the model outside of transaction.");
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
            document = new SampleDocument($"{Id}/{link.Id}", new SampleProject(link.Name, ModelSize.Medium, Variant: 1), Session, link);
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
        var changes = GetChanges();

        if (elements.Any(static element => !element.CanBeDeleted))
        {
            throw new ArgumentException("ElementId cannot be deleted.");
        }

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

        changes.Delete(deletedElements, () => Restore(deletedElements));

        return deletedElements;
    }

    /// <summary>
    ///     Returns deleted elements to their places in the document.
    /// </summary>
    /// <param name="elements">The elements that <see cref="Delete" /> returned.</param>
    private void Restore(IReadOnlyCollection<SampleElement> elements)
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

    private SampleElement CreateElement(SampleCategory category, int index, long id)
    {
        return category.Identifier switch
        {
            BuiltInCategory.OST_Walls => new SampleWall(this, category, index, id),
            BuiltInCategory.OST_Rooms => new SampleRoom(this, category, index, id),
            BuiltInCategory.OST_Floors => new SampleFloor(this, category, index, id),
            BuiltInCategory.OST_DuctCurves => new SampleDuct(this, category, index, id),
            _ when category.TypeNames.Count > 0 => new SampleFamilyInstance(this, category, index, id),
            _ => new SampleElement(this, category, index, id)
        };
    }
}
