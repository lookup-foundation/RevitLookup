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

using System.Collections;
using System.Globalization;
using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents a document with elements.
/// </summary>
/// <param name="id">The identifier of the document.</param>
internal sealed class SampleDocument(string id)
{
    private EventHandler<SampleEventArgs>? _saving;

    /// <summary>
    ///     An event that is raised before the document is saved.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The document is closed.</exception>
    public event EventHandler<SampleEventArgs>? Saving
    {
        add => _saving += value;
        remove
        {
            ObjectDisposedException.ThrowIf(!IsOpen, this);
            _saving -= value;
        }
    }

    /// <summary>
    ///     Gets the identifier of the document.
    /// </summary>
    public string Id { get; } = id;

    /// <summary>
    ///     Gets the elements by their IDs.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The document is closed.</exception>
    public Dictionary<long, SampleElement> Elements
    {
        get
        {
            ObjectDisposedException.ThrowIf(!IsOpen, this);

            return field;
        }
    } = [];

    /// <summary>
    ///     Gets or initializes the document with the link, or <see langword="null" /> if the document isn't linked.
    /// </summary>
    internal SampleDocument? Host { get; init; }

    /// <summary>
    ///     Gets or initializes the ID of the link in <see cref="Host" />.
    /// </summary>
    internal long LinkId { get; init; }

    /// <summary>
    ///     Gets or sets a value indicating whether the document is open.
    /// </summary>
    public bool IsOpen { get; set; } = true;

    /// <summary>
    ///     Gets or sets the active view, or <see langword="null" /> if the document has none.
    /// </summary>
    public SampleView? ActiveView { get; set; }

    /// <summary>
    ///     Adds an element to the document.
    /// </summary>
    /// <typeparam name="TElement">The type of the element.</typeparam>
    /// <param name="element">The element.</param>
    /// <returns>The added element.</returns>
    public TElement Add<TElement>(TElement element) where TElement : SampleElement
    {
        element.Document = this;
        Elements.Add(element.Id, element);

        return element;
    }

    /// <summary>
    ///     Saves the document.
    /// </summary>
    internal void Save()
    {
        _saving?.Invoke(this, new SampleEventArgs());
    }
}

/// <summary>
///     Represents the arguments of an event.
/// </summary>
/// <param name="document">The document of the event, or <see langword="null" /> if the arguments contain none.</param>
internal sealed class SampleEventArgs(SampleDocument? document = null) : EventArgs
{
    /// <summary>
    ///     Gets the document of the event.
    /// </summary>
    public SampleDocument? Document
    {
        get
        {
            ReadCount++;

            return document;
        }
    }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit contains the arguments.
    /// </summary>
    internal bool IsValid { get; set; } = true;

    /// <summary>
    ///     Gets the number of the calls of the members.
    /// </summary>
    internal int ReadCount { get; private set; }
}

/// <summary>
///     Represents an element of a document.
/// </summary>
internal class SampleElement
{
    /// <summary>
    ///     Gets or initializes the ID of the element.
    /// </summary>
    public required long Id { get; init; }

    /// <summary>
    ///     Gets or sets the name of the element.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the document of the element.
    /// </summary>
    public SampleDocument Document { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the geometry, or <see langword="null" /> if the element has none.
    /// </summary>
    internal ShapeModel? Shape { get; set; }

    /// <summary>
    ///     Gets or sets the name of the category, or <see langword="null" /> if the element has none.
    /// </summary>
    internal string? Category { get; set; }

    /// <summary>
    ///     Gets or sets the ID of the level, or <see langword="null" /> if the element belongs to none.
    /// </summary>
    internal long? LevelId { get; set; }

    /// <summary>
    ///     Gets or sets the ID of the type, or <see langword="null" /> if the element has none.
    /// </summary>
    internal long? TypeId { get; set; }

    /// <summary>
    ///     Gets or sets the unique ID.
    /// </summary>
    internal string? UniqueId { get; set; }

    /// <summary>
    ///     Gets or sets the IFC GUID.
    /// </summary>
    internal string? IfcGuid { get; set; }

    /// <summary>
    ///     Gets or sets the mark.
    /// </summary>
    internal string? Mark { get; set; }

    /// <summary>
    ///     Gets a collection of the parameters in another order than in the Properties palette.
    /// </summary>
    public SampleParameterSet ParameterSet => new(Parameters.AsEnumerable().Reverse());

    /// <summary>
    ///     Gets the parameters in the order of the Properties palette.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The document is closed.</exception>
    internal List<SampleParameter> Parameters
    {
        get
        {
            ObjectDisposedException.ThrowIf(Document is { IsOpen: false }, this);

            return field;
        }
    } = [];

    /// <summary>
    ///     Gets the elements that the document deletes together with this one.
    /// </summary>
    internal List<SampleElement> Dependents { get; } = [];
}

/// <summary>
///     Represents the ID of an element that a member returns.
/// </summary>
/// <param name="Value">The number.</param>
internal sealed record SampleElementId(long Value);

/// <summary>
///     Represents a collection of parameters.
/// </summary>
/// <param name="parameters">The parameters.</param>
internal sealed class SampleParameterSet(IEnumerable<SampleParameter> parameters) : IEnumerable
{
    private readonly SampleParameter[] _parameters = parameters.ToArray();

    /// <summary>
    ///     Gets the number of the parameters.
    /// </summary>
    public int Size => _parameters.Length;

    /// <inheritdoc />
    public IEnumerator GetEnumerator()
    {
        return _parameters.GetEnumerator();
    }
}

/// <summary>
///     Represents a parameter of an element.
/// </summary>
/// <param name="name">The name in the language of Revit.</param>
/// <param name="value">The text, the number, the length, the element, or <see langword="null" /> if the parameter has no value.</param>
internal sealed class SampleParameter(string name, object? value)
{
    private static long _lastId;

    /// <summary>
    ///     Gets or initializes the ID. A built-in parameter has the same one in each element.
    /// </summary>
    public long Id { get; init; } = Interlocked.Increment(ref _lastId);

    /// <summary>
    ///     Gets the name in the language of Revit.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     Gets or sets the value.
    /// </summary>
    public object? Value { get; set; } = value;

    /// <summary>
    ///     Gets or initializes the group in the language of Revit.
    /// </summary>
    public string Group { get; init; } = string.Empty;

    /// <summary>
    ///     Gets or initializes the identifier in the Revit API, or <see langword="null" /> for another parameter.
    /// </summary>
    public string? BuiltInParameter { get; init; }

    /// <summary>
    ///     Gets or initializes the GUID, or <see langword="null" /> if the parameter isn't shared.
    /// </summary>
    public Guid? Guid { get; init; }

    /// <summary>
    ///     Gets or initializes the text that Revit shows for the number of an option.
    /// </summary>
    public string? ValueText { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the parameter has the values Yes and No.
    /// </summary>
    public bool IsYesNo { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the Properties palette hides the parameter.
    /// </summary>
    public bool IsHidden { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether a person can't change the value.
    /// </summary>
    public bool IsReadOnly { get; init; }

    /// <summary>
    ///     Gets or initializes the action that runs before each read of the value.
    /// </summary>
    public Action? Reading { get; init; }
}

/// <summary>
///     Represents the place of a linked document.
/// </summary>
/// <param name="document">The linked document.</param>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed class SampleLink(SampleDocument document) : SampleElement
{
    /// <summary>
    ///     Gets the linked document.
    /// </summary>
    /// <remarks>The member of Revit is a method. The add-in calls the methods of .NET and of the Revit API, therefore the sample has a property.</remarks>
    public SampleDocument GetLinkDocument => document;
}

/// <summary>
///     Represents an image.
/// </summary>
/// <param name="width">The number of pixels in a row.</param>
/// <param name="height">The number of rows.</param>
internal sealed class SampleImage(int width, int height)
{
    /// <summary>
    ///     Gets the number of pixels in a row.
    /// </summary>
    public int Width { get; } = width;

    /// <summary>
    ///     Gets the number of rows.
    /// </summary>
    public int Height { get; } = height;
}

/// <summary>
///     Represents a level.
/// </summary>
internal sealed class SampleLevel : SampleElement
{
    /// <summary>
    ///     Gets or initializes the elevation in feet.
    /// </summary>
    public double Elevation { get; init; }
}

/// <summary>
///     Represents a view.
/// </summary>
internal sealed class SampleView : SampleElement
{
    /// <summary>
    ///     Gets the IDs of the elements that the view shows, or <see langword="null" /> if the view shows none.
    /// </summary>
    internal List<long>? VisibleElements { get; init; }
}

/// <summary>
///     Represents a room, whose members share their names with others.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed class SampleRoom : SampleElement
{
    /// <summary>
    ///     An event that is raised after a room receives another number.
    /// </summary>
    public static event EventHandler? Renumbered;

    /// <summary>
    ///     Gets the name of the element with the number of the room.
    /// </summary>
    public new string Name => $"{base.Name} {Number}";

    /// <summary>
    ///     Gets or sets the number of the room.
    /// </summary>
    public string Number
    {
        get;
        set
        {
            field = value;
            Renumbered?.Invoke(this, EventArgs.Empty);
        }
    } = string.Empty;

    /// <summary>
    ///     Returns the text of the room.
    /// </summary>
    /// <param name="format">The format of the text.</param>
    /// <returns>The formatted text.</returns>
    public string ToString(string format)
    {
        return string.Format(CultureInfo.InvariantCulture, format, Name);
    }
}

/// <summary>
///     Represents a type of walls.
/// </summary>
internal sealed class SampleWallType : SampleElement
{
    /// <summary>
    ///     Gets the layers of the type.
    /// </summary>
    public List<SampleLayer> Layers { get; } = [];
}

/// <summary>
///     Represents a layer, which isn't an element.
/// </summary>
/// <param name="name">The name of the layer.</param>
/// <param name="width">The width of the layer.</param>
internal sealed class SampleLayer(string name, double width)
{
    /// <summary>
    ///     Gets the name of the layer.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     Gets the width of the layer.
    /// </summary>
    public double Width { get; } = width;

    /// <summary>
    ///     Gets a value indicating whether Revit contains the layer.
    /// </summary>
    public bool IsValid { get; set; } = true;
}

/// <summary>
///     Represents the exception of a call that changes a document without a transaction.
/// </summary>
internal sealed class SampleTransactionException() : InvalidOperationException("The document has no open transaction.");

/// <summary>
///     Represents a length with a specification.
/// </summary>
/// <param name="feet">The length in the internal unit.</param>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed class SampleLength(double feet)
{
    /// <summary>
    ///     Gets the length in the internal unit.
    /// </summary>
    public double Feet { get; } = feet;
}

/// <summary>
///     Represents a box, whose edges have different lengths.
/// </summary>
internal sealed class SampleBox
{
    /// <summary>
    ///     Gets the shortest edge.
    /// </summary>
    public SampleEdge ShortestEdge => Edges[0];

    /// <summary>
    ///     Gets the edges from the shortest to the longest one.
    /// </summary>
    public IReadOnlyList<SampleEdge> Edges { get; } = [new(1), new(2), new(10)];

    /// <summary>
    ///     Gets the corner with the largest coordinates.
    /// </summary>
    public SamplePoint Corner { get; } = new(10, -2, 0);

    /// <summary>
    ///     Gets the direction of the longest edge.
    /// </summary>
    public SamplePoint Direction { get; } = new(1, 0, 0);
}

/// <summary>
///     Represents a point or a direction.
/// </summary>
/// <param name="X">The first coordinate in the internal unit.</param>
/// <param name="Y">The second coordinate in the internal unit.</param>
/// <param name="Z">The third coordinate in the internal unit.</param>
internal sealed record SamplePoint(double X, double Y, double Z);

/// <summary>
///     Represents an edge, which its length describes.
/// </summary>
/// <param name="feet">The length in the internal unit.</param>
internal sealed class SampleEdge(double feet)
{
    /// <summary>
    ///     Gets the length in the internal unit.
    /// </summary>
    internal double Feet { get; } = feet;
}

/// <summary>
///     Represents a color.
/// </summary>
internal sealed class SampleColor;

/// <summary>
///     Represents a wall.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed class SampleWall : SampleElement
{
    private int _flipCount;

    /// <summary>
    ///     Gets or sets the type of the wall.
    /// </summary>
    public SampleWallType? WallType { get; set; }

    /// <summary>
    ///     Gets or sets the day of the week of the construction.
    /// </summary>
    public DayOfWeek ConstructionDay { get; set; } = DayOfWeek.Monday;

    /// <summary>
    ///     Gets or sets the number of the layers. A wall has at least one layer.
    /// </summary>
    public int LayerCount
    {
        get;
        set => field = value > 0 ? value : throw new InvalidOperationException("The wall requires a layer.");
    } = 1;

    /// <summary>
    ///     Gets or sets the height in the internal unit.
    /// </summary>
    public double Height { get; set; } = 10;

    /// <summary>
    ///     Gets the member that throws an exception.
    /// </summary>
    public string Material => throw new InvalidOperationException("The wall has no material.");

    /// <summary>
    ///     Gets the member that requires a transaction.
    /// </summary>
    public string FlippedSide => IsInTransaction ? $"Flipped {++_flipCount} times" : throw new SampleTransactionException();

    /// <summary>
    ///     Gets or sets a value indicating whether a transaction is open.
    /// </summary>
    internal bool IsInTransaction { get; set; }

    /// <summary>
    ///     Gets the number of calls of <see cref="Demolish" />.
    /// </summary>
    internal int DemolishCount { get; private set; }

    /// <summary>
    ///     Gets or sets the action that runs during a call of <see cref="DescribeRepair" />.
    /// </summary>
    internal Action? Repairing { get; set; }

    /// <summary>
    ///     Demolishes the wall.
    /// </summary>
    public void Demolish()
    {
        DemolishCount++;
    }

    /// <summary>
    ///     Finds a neighbor by its ID.
    /// </summary>
    /// <param name="neighbor">The neighbor.</param>
    /// <returns>The name of the neighbor.</returns>
    public string FindNeighbor(SampleElement neighbor)
    {
        return $"Element {neighbor.Name}";
    }

    /// <summary>
    ///     Finds a neighbor by its name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The name of the neighbor.</returns>
    public string FindNeighbor(string name)
    {
        return $"Text {name}";
    }

    /// <summary>
    ///     Returns the document that the call receives.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="day">The day.</param>
    /// <returns>The document and the day.</returns>
    public string DescribeSchedule(SampleDocument document, DayOfWeek day)
    {
        return $"{document.Id} {day}";
    }

    /// <summary>
    ///     Returns the arguments that the call receives.
    /// </summary>
    /// <param name="isUrgent"><see langword="true" /> if the repair is urgent; otherwise, <see langword="false" />.</param>
    /// <param name="day">The day, or <see langword="null" />.</param>
    /// <returns>The arguments.</returns>
    public string DescribeRepair(bool isUrgent, DayOfWeek? day)
    {
        Repairing?.Invoke();

        return $"{(isUrgent ? "Urgent" : "Planned")}, {day?.ToString() ?? "any day"}";
    }

    /// <summary>
    ///     Measures the wall.
    /// </summary>
    /// <param name="shape">A shape that no text describes.</param>
    /// <param name="height">The height.</param>
    /// <returns><see langword="true" /> if the wall has a height; otherwise, <see langword="false" />.</returns>
    public bool TryMeasure(ShapeModel? shape, out double height)
    {
        height = 1;

        return shape is null;
    }

    /// <summary>
    ///     Returns the type argument.
    /// </summary>
    /// <param name="name">The name of a field.</param>
    /// <typeparam name="TField">The type of the field.</typeparam>
    /// <returns>The name of the type.</returns>
    public string GetField<TField>(string name)
    {
        return $"{name} {typeof(TField)}";
    }

    /// <summary>
    ///     Returns the type argument.
    /// </summary>
    /// <typeparam name="TField">The type of the fields.</typeparam>
    /// <returns>The name of the type.</returns>
    public string ListFields<TField>()
    {
        return $"{typeof(TField)}";
    }

    /// <summary>
    ///     Returns the names of the neighbors and the days that the call receives.
    /// </summary>
    /// <param name="neighbors">The neighbors.</param>
    /// <param name="days">The days.</param>
    /// <returns>The names and the days.</returns>
    public string DescribeVisits(ISet<SampleElement> neighbors, IReadOnlyList<DayOfWeek> days)
    {
        return $"{string.Join(", ", neighbors.Select(static neighbor => neighbor.Name))}: {string.Join(", ", days)}";
    }

    /// <summary>
    ///     Returns the arguments that the call receives.
    /// </summary>
    /// <param name="note">The note, or <see langword="null" />.</param>
    /// <param name="height">The height, or <see langword="null" />.</param>
    /// <param name="day">The day.</param>
    /// <returns>The arguments.</returns>
    public string DescribeInspection(string? note = null, double? height = 3.28, DayOfWeek day = DayOfWeek.Friday)
    {
        return FormattableString.Invariant($"{note ?? "no note"}, {height?.ToString(CultureInfo.InvariantCulture) ?? "no height"}, {day}");
    }
}

/// <summary>
///     Represents the ribbon, whose tabs a path selects by their names.
/// </summary>
internal sealed class SampleRibbon
{
    /// <summary>
    ///     Gets the tabs. Each one has a panel with two buttons.
    /// </summary>
    public IReadOnlyList<SampleRibbonPart> Tabs { get; } = [CreateTab("Architecture"), CreateTab("Structure")];

    private static SampleRibbonPart CreateTab(string name)
    {
        return new SampleRibbonPart(name, [new SampleRibbonPart("Build", [new SampleRibbonPart("Wall", []), new SampleRibbonPart(null, [])])]);
    }
}

/// <summary>
///     Represents a tab, a panel, or a button.
/// </summary>
/// <param name="name">The name, or <see langword="null" /> for a button without a text.</param>
/// <param name="items">The panels of a tab or the buttons of a panel.</param>
internal sealed class SampleRibbonPart(string? name, IReadOnlyList<SampleRibbonPart> items)
{
    /// <summary>
    ///     Gets the name.
    /// </summary>
    internal string? Name { get; } = name;

    /// <summary>
    ///     Gets the panels of a tab or the buttons of a panel.
    /// </summary>
    internal IReadOnlyList<SampleRibbonPart> Items { get; } = items;
}

/// <summary>
///     Represents a command of the ribbon.
/// </summary>
/// <param name="name">The name in the API.</param>
internal sealed class SampleCommand(string name)
{
    /// <summary>
    ///     Gets the name in the API.
    /// </summary>
    internal string Name { get; } = name;
}

/// <summary>
///     Represents a schema of the extensible storage.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="Guid">The GUID.</param>
internal sealed record SampleSchema(string Name, Guid Guid);

/// <summary>
///     Represents an external service.
/// </summary>
/// <param name="Name">The name.</param>
internal sealed record SampleService(string Name);

/// <summary>
///     Represents a rule that checks a model.
/// </summary>
/// <param name="isEnabled"><see langword="true" /> if Revit runs the rule; otherwise, <see langword="false" />.</param>
/// <param name="summary">The explanation of the rule, or <see langword="null" />.</param>
/// <param name="name">The name of the rule, or <see langword="null" />.</param>
internal sealed class SampleRule(bool isEnabled, string? summary = null, string? name = null)
{
    /// <summary>
    ///     Gets the name of the rule.
    /// </summary>
    internal string? Name { get; } = name;

    /// <summary>
    ///     Gets the explanation of the rule.
    /// </summary>
    internal string? Summary { get; } = summary;

    /// <summary>
    ///     Gets a value indicating whether Revit runs the rule.
    /// </summary>
    public bool IsEnabled { get; } = isEnabled;
}
