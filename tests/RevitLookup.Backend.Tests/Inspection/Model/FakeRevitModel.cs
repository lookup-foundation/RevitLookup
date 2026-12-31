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

using System.Globalization;
using System.Reflection;
using System.Text;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using CompoundStructureLayer = RevitLookup.Contracts.Inspection.Previews.CompoundStructureLayer;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents a model whose elements are objects of .NET.
/// </summary>
/// <param name="descriptors">The descriptors of the types.</param>
internal sealed class FakeRevitModel(DescriptorMap descriptors) : IRevitModel<SampleDocument>
{
    private const double MillimetersInFoot = 304.8;

    private readonly List<SampleDocument> _documents = [];
    private readonly List<SampleDocument> _linkedDocuments = [];

    private SampleDocument? _activeDocument;

    /// <inheritdoc />
    public event EventHandler? DocumentClosed;

    /// <summary>
    ///     Gets or sets the messages of Revit that roll back the next transaction.
    /// </summary>
    public IReadOnlyList<string> RejectionMessages { get; set; } = [];

    /// <summary>
    ///     Gets the documents of the transactions with their results.
    /// </summary>
    public List<(SampleDocument Document, bool IsCommitted)> Transactions { get; } = [];

    /// <summary>
    ///     Gets the names of the transactions.
    /// </summary>
    public List<string> TransactionNames { get; } = [];

    /// <summary>
    ///     Gets or sets the warnings of Revit about each transaction.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; set; } = [];

    /// <summary>
    ///     Gets the elements whose commands were checked.
    /// </summary>
    public List<SampleElement> CheckedElements { get; } = [];

    /// <inheritdoc />
    public DescriptorMap Descriptors { get; } = descriptors;

    /// <summary>
    ///     Gets the open documents.
    /// </summary>
    public IReadOnlyList<SampleDocument> Documents => _documents;

    /// <summary>
    ///     Gets the objects of the session by their names in a path.
    /// </summary>
    public Dictionary<string, object> PathStarts { get; } = [];

    /// <inheritdoc />
    public SampleDocument? ActiveDocument => _activeDocument is { IsOpen: true } ? _activeDocument : _documents.FirstOrDefault();

    /// <summary>
    ///     Opens a document.
    /// </summary>
    /// <param name="id">The identifier of the document.</param>
    /// <returns>The document. The first one is active until another one is activated.</returns>
    public SampleDocument OpenDocument(string id)
    {
        var document = new SampleDocument(id);
        _documents.Add(document);

        return document;
    }

    /// <summary>
    ///     Activates the window of a document.
    /// </summary>
    /// <param name="document">The open document.</param>
    public void Activate(SampleDocument document)
    {
        _activeDocument = document;
    }

    /// <summary>
    ///     Links a document to another one.
    /// </summary>
    /// <param name="host">The document that receives the link.</param>
    /// <param name="linkId">The ID of the link.</param>
    /// <param name="id">The identifier of the linked document.</param>
    /// <returns>The linked document.</returns>
    public SampleDocument OpenLink(SampleDocument host, long linkId, string id)
    {
        var document = new SampleDocument(id) { Host = host, LinkId = linkId };
        host.Add(new SampleLink(document) { Id = linkId });
        _linkedDocuments.Add(document);

        return document;
    }

    /// <summary>
    ///     Closes a document.
    /// </summary>
    /// <param name="document">The document.</param>
    public void CloseDocument(SampleDocument document)
    {
        document.IsOpen = false;
        _documents.Remove(document);
        DocumentClosed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public SampleDocument? FindDocument(string documentId)
    {
        return _documents.Concat(_linkedDocuments).FirstOrDefault(document => document.Id == documentId);
    }

    /// <inheritdoc />
    public string GetDocumentId(SampleDocument document)
    {
        return document.Id;
    }

    /// <inheritdoc />
    public bool IsOpen(SampleDocument document)
    {
        return document.IsOpen;
    }

    /// <inheritdoc />
    public SampleDocument GetHostDocument(SampleDocument document)
    {
        return document.Host is { } host ? GetHostDocument(host) : document;
    }

    /// <inheritdoc />
    public SampleDocument? GetDocument(object value)
    {
        return value as SampleDocument ?? (value as SampleElement)?.Document;
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return value is SampleRibbon;
    }

    /// <inheritdoc />
    public SampleDocument? FindEventDocument(EventArgs eventArgs)
    {
        return (eventArgs as SampleEventArgs)?.Document;
    }

    /// <inheritdoc />
    public object? FindPathStart(string name, SampleDocument? document)
    {
        if (name == "Document")
        {
            return document;
        }

        if (PathStarts.TryGetValue(name, out var pathStart))
        {
            return pathStart;
        }

        return document is not null && long.TryParse(name, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var elementId) ? FindElement(document, elementId) : null;
    }

    /// <inheritdoc />
    public string? GetPathStart(object value)
    {
        return value switch
        {
            SampleDocument document => GetLinkPath(document) ?? "Document",
            SampleElement element when GetLinkPath(element.Document) is { } linkPath => $"{linkPath}.{element.Id.ToString(CultureInfo.InvariantCulture)}",
            SampleElement element => element.Id.ToString(CultureInfo.InvariantCulture),
            _ => null
        };
    }

    /// <inheritdoc />
    public object GetItemSource(object value)
    {
        return value is SampleRibbon ribbon ? ribbon.Tabs : value;
    }

    /// <inheritdoc />
    public long? GetElementId(object value)
    {
        return (value as SampleElement)?.Id;
    }

    /// <inheritdoc />
    public string? GetIdentity(object value, SampleDocument? document)
    {
        return value switch
        {
            SampleDocument openDocument => GetDocumentId(openDocument),
            SampleElement element => $"{GetDocumentId(element.Document)}/{element.Id.ToString(CultureInfo.InvariantCulture)}",
            _ => null
        };
    }

    /// <inheritdoc />
    public string GetElementName(object element)
    {
        return element is SampleView view ? $"Floor Plan: {view.Name}" : ((SampleElement)element).Name;
    }

    /// <inheritdoc />
    public object? FindElement(SampleDocument document, long elementId)
    {
        return document.Elements.GetValueOrDefault(elementId);
    }

    /// <inheritdoc />
    public IReadOnlyList<object> GetParameters(object value)
    {
        return FindParameters(value);
    }

    /// <inheritdoc />
    public object? FindParameter(object value, string key)
    {
        var parameters = FindParameters(value);

        return parameters.Find(parameter => parameter.BuiltInParameter == key || parameter.Guid?.ToString() == key) ?? parameters.Find(parameter => parameter.Name == key);
    }

    /// <inheritdoc />
    public InspectedMember DescribeParameter(object parameter, object owner)
    {
        var sampleParameter = (SampleParameter)parameter;

        return new InspectedMember
        {
            Kind = MemberKind.Parameter,
            Name = sampleParameter.Name,
            Group = sampleParameter.Group,
            BuiltInParameter = sampleParameter.BuiltInParameter,
            Guid = sampleParameter.Guid,
            DeclaringType = (owner is SampleParameterSet parameters ? parameters.Element : owner).GetType().ToString(),
            ReturnType = "System.Object",
            CanWrite = sampleParameter.Text is not null,
            State = MemberState.Pending
        };
    }

    /// <inheritdoc />
    /// <remarks>A parameter with a <see cref="SampleLength" /> has a unit.</remarks>
    public object ReadParameter(object parameter, UnitSystem unitSystem)
    {
        var sampleParameter = (SampleParameter)parameter;
        var value = sampleParameter.Text ?? sampleParameter.Read.Invoke();

        return value is SampleLength length ? ConvertLength(length.Feet, unitSystem) : value;
    }

    /// <inheritdoc />
    public bool IsValid(object value)
    {
        return value is not (SampleLayer { IsValid: false } or SampleEventArgs { IsValid: false } or SampleDocument { IsOpen: false });
    }

    /// <inheritdoc />
    public IReadOnlyList<ObjectAction> GetActions(object value, SampleDocument? document)
    {
        if (value is not SampleElement element)
        {
            return [];
        }

        CheckedElements.Add(element);

        return [new ObjectAction { Id = "delete", Name = "Delete", CanExecute = document is { IsOpen: true }, ChangesModel = true }];
    }

    /// <inheritdoc />
    public string? GetRowText(Descriptor? descriptor)
    {
        return (descriptor as SampleRuleDescriptor)?.RowText;
    }

    /// <inheritdoc />
    public string? GetSummary(Descriptor? descriptor)
    {
        return (descriptor as SampleRuleDescriptor)?.Summary;
    }

    /// <inheritdoc />
    public (int Width, int Height)? GetImageSize(object value)
    {
        return value is SampleImage image ? (image.Width, image.Height) : null;
    }

    /// <inheritdoc />
    public PreviewKind? GetPreviewKind(Descriptor? descriptor)
    {
        return descriptor switch
        {
            SampleWallTypeDescriptor => PreviewKind.CompoundStructure,
            SampleImageDescriptor => PreviewKind.Image,
            _ => null
        };
    }

    /// <inheritdoc />
    /// <remarks>The content of an image is the text with the limits of the request.</remarks>
    public ObjectPreview? ReadPreview(Descriptor? descriptor, InspectedSource<SampleDocument> source, GetPreviewRequest request)
    {
        return descriptor switch
        {
            SampleWallTypeDescriptor { WallType: var wallType } => new CompoundStructurePreview
            {
                Layers = wallType.Layers.ConvertAll(layer => new CompoundStructureLayer { Function = layer.Name, WidthMillimeters = layer.Width * MillimetersInFoot, Width = ConvertLength(layer.Width, request.Units) }),
                Width = ConvertLength(wallType.Layers.Sum(static layer => layer.Width), request.Units)
            },
            SampleImageDescriptor => new ImagePreview { MediaType = "image/png", Content = Encoding.UTF8.GetBytes($"{request.MaxWidthPixels} × {request.MaxHeightPixels}") },
            _ => null
        };
    }

    /// <inheritdoc />
    public ShapeModel? ReadShape(Descriptor? descriptor, object value)
    {
        return (value as SampleElement)?.Shape;
    }

    /// <inheritdoc />
    public InspectedValue? ConvertValue(object value)
    {
        return value switch
        {
            SampleColor => new ColorValue { Hex = "#336699", Text = "#336699" },
            SamplePoint point => new VectorValue { X = point.X, Y = point.Y, Z = point.Z, Text = $"{point.X}, {point.Y}, {point.Z}" },
            _ => null
        };
    }

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, SampleDocument? document, UnitSystem unitSystem)
    {
        return owner is SampleLength ? ConvertLength(value, unitSystem) : null;
    }

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(Descriptor? descriptor, SampleDocument? document, UnitSystem unitSystem)
    {
        return descriptor is SampleEdgeDescriptor edge ? ConvertLength(edge.Feet, unitSystem) : null;
    }

    /// <inheritdoc />
    /// <remarks>The direction (1, 0, 0) has no unit.</remarks>
    public IReadOnlyList<QuantityValue>? ConvertCoordinates(object value, SampleDocument? document, UnitSystem unitSystem)
    {
        return value is SamplePoint point && point != new SamplePoint(1, 0, 0) ? [ConvertLength(point.X, unitSystem), ConvertLength(point.Y, unitSystem), ConvertLength(point.Z, unitSystem)] : null;
    }

    /// <inheritdoc />
    /// <remarks>Each quantity is a length. The text of the angle is the name of the document.</remarks>
    public ConvertNumberResult ConvertNumber(double value, SampleDocument? document, UnitSystem unitSystem)
    {
        var length = ConvertLength(value, unitSystem);

        return new ConvertNumberResult { Length = length, Area = length, Volume = length, Angle = length with { Text = document?.Id ?? "No document" } };
    }

    /// <inheritdoc />
    public bool IsColor(Type type)
    {
        return type == typeof(SampleColor);
    }

    /// <inheritdoc />
    public ArgumentKind GetArgumentKind(Type type)
    {
        return type == typeof(SampleElement) ? ArgumentKind.ElementId : ArgumentKind.Unsupported;
    }

    /// <inheritdoc />
    public bool IsDocumentObject(Type type)
    {
        return type == typeof(SampleElement);
    }

    /// <inheritdoc />
    public object? ParseArgument(string text, Type type, SampleDocument? document)
    {
        return type == typeof(SampleElement) ? FindPathStart(text, document) : null;
    }

    /// <inheritdoc />
    public bool IsTransactionRequired(Exception exception)
    {
        return exception is SampleTransactionException;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> RunInTransaction(SampleDocument document, string name, Func<bool> call)
    {
        TransactionNames.Add(name);
        var elements = document.Elements.ToArray();
        var texts = elements.SelectMany(static element => element.Value.OrderedParameters).Select(static parameter => (Parameter: parameter, parameter.Text)).ToArray();
        var isCommitted = false;

        try
        {
            isCommitted = Run(document, call);

            return Warnings;
        }
        finally
        {
            Transactions.Add((document, isCommitted));

            if (!isCommitted)
            {
                document.Elements.Clear();
                Array.ForEach(elements, element => document.Elements.Add(element.Key, element.Value));
                Array.ForEach(texts, static text => text.Parameter.Text = text.Text);
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>A parameter accepts each text except an empty one. Revit states no reason for a text of spaces.</remarks>
    public bool TryWriteParameter(object parameter, string text, out string? reason)
    {
        reason = text.Length == 0 ? "The value is missing." : null;
        var isValid = text.Trim().Length > 0;

        if (isValid)
        {
            ((SampleParameter)parameter).Text = text;
        }

        return isValid;
    }

    /// <inheritdoc />
    public int DeleteElements(SampleDocument document, IReadOnlyCollection<long> elementIds)
    {
        var elements = elementIds.Select(elementId => document.Elements[elementId]).SelectMany(static element => element.Dependents.Append(element)).Distinct().ToArray();

        if (elements.Contains(document.ActiveView))
        {
            throw new InvalidOperationException("ElementId cannot be deleted.");
        }

        return elements.Count(element => document.Elements.Remove(element.Id));
    }

    private bool Run(SampleDocument document, Func<bool> call)
    {
        var walls = document.Elements.Values.OfType<SampleWall>().ToList();
        walls.ForEach(static wall => wall.IsInTransaction = true);
        var isCommitted = call.Invoke() && RejectionMessages.Count == 0;
        walls.ForEach(static wall => wall.IsInTransaction = false);

        if (RejectionMessages.Count > 0)
        {
            throw new ContractException(new RevitRejectedError { Messages = RejectionMessages });
        }

        return isCommitted;
    }

    private static List<SampleParameter> FindParameters(object value)
    {
        return value switch
        {
            SampleElement element => element.OrderedParameters,
            SampleParameterSet parameters => parameters.Element.OrderedParameters,
            _ => []
        };
    }

    private static string? GetLinkPath(SampleDocument? document)
    {
        if (document?.Host is not { } host)
        {
            return null;
        }

        var link = $"{document.LinkId.ToString(CultureInfo.InvariantCulture)}.GetLinkDocument()";

        return GetLinkPath(host) is { } hostPath ? $"{hostPath}.{link}" : link;
    }

    private static QuantityValue ConvertLength(double feet, UnitSystem unitSystem)
    {
        var (value, unit) = unitSystem is UnitSystem.Imperial ? (feet, "ft") : (feet * MillimetersInFoot, "mm");

        return new QuantityValue { Value = value, Unit = unit, InternalValue = feet, Text = $"{value.ToString("G15", CultureInfo.InvariantCulture)} {unit}" };
    }
}

/// <summary>
///     Describes an object by functions that a test defines.
/// </summary>
/// <param name="configure">The function that adds the members.</param>
internal sealed class ConfiguredDescriptor(Action<IMemberConfigurator> configure) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configure.Invoke(configuration);
    }
}

/// <summary>
///     Describes a type of walls, which has a drawing.
/// </summary>
/// <param name="wallType">The type of walls.</param>
internal sealed class SampleWallTypeDescriptor(SampleWallType wallType) : Descriptor
{
    /// <summary>
    ///     Gets the type of walls.
    /// </summary>
    public SampleWallType WallType { get; } = wallType;
}

/// <summary>
///     Describes an edge by its length.
/// </summary>
/// <param name="edge">The edge.</param>
internal sealed class SampleEdgeDescriptor(SampleEdge edge) : Descriptor
{
    /// <summary>
    ///     Gets the length in the internal unit.
    /// </summary>
    public double Feet => edge.Feet;
}

/// <summary>
///     Describes a rule, which has a text in the tree.
/// </summary>
/// <param name="rule">The rule.</param>
internal sealed class SampleRuleDescriptor(SampleRule rule) : Descriptor
{
    /// <summary>
    ///     Gets the text in the tree.
    /// </summary>
    public string? RowText => rule.IsEnabled ? null : "Off";

    /// <summary>
    ///     Gets the explanation of the rule.
    /// </summary>
    public string? Summary => rule.Summary;
}

/// <summary>
///     Describes an image, which has a drawing.
/// </summary>
internal sealed class SampleImageDescriptor : Descriptor;
