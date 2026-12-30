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
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Sessions;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Benchmarks;

/// <summary>
///     Represents a document.
/// </summary>
internal sealed class SampleDocument
{
    /// <summary>
    ///     Gets or initializes the elements. The index of an element is its ID.
    /// </summary>
    public IReadOnlyList<SampleElement> Elements { get; init; } = [];
}

/// <summary>
///     Represents an object whose members a descriptor defines.
/// </summary>
internal sealed class SampleObject;

/// <summary>
///     Defines members with the kinds of values that the objects of Revit return.
/// </summary>
internal sealed class SampleObjectDescriptor : Descriptor, IDescriptorConfigurator
{
    /// <summary>
    ///     The number of members.
    /// </summary>
    public const int MemberCount = 200;

    private static readonly List<int> Items = [..Enumerable.Range(0, 100)];
    private static readonly SampleDocument Target = new();

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        for (var i = 0; i < MemberCount; i++)
        {
            var number = i;

            configuration.Extension($"Member{number}").Register(() => GetValue(number));
        }
    }

    private static object? GetValue(int number)
    {
        return (number % 5) switch
        {
            0 => Target,
            1 => "Gypsum Wall Board",
            2 => number * 0.1,
            3 => Items,
            _ => null
        };
    }
}

/// <summary>
///     Represents a thread that runs a portion during the call that posts it.
/// </summary>
internal sealed class ImmediateRevitThread : IRevitThread
{
    /// <inheritdoc />
    public bool TryPost(Action action)
    {
        action.Invoke();

        return true;
    }

    /// <inheritdoc />
    public WaitReason GetWaitReason()
    {
        return WaitReason.CommandActive;
    }
}

/// <summary>
///     Represents a model with one document.
/// </summary>
/// <param name="document">The document.</param>
internal sealed class SampleModel(SampleDocument document) : IRevitModel<SampleDocument>
{
    private readonly SampleObject _object = new();

    /// <inheritdoc />
    public event EventHandler? DocumentClosed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public DescriptorMap Descriptors { get; } = DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder()
        .Add<SampleObject>(static _ => new SampleObjectDescriptor())
        .Build());

    /// <inheritdoc />
    public SampleDocument ActiveDocument => document;

    /// <inheritdoc />
    public SampleDocument FindDocument(string documentId) => document;

    /// <inheritdoc />
    public string GetDocumentId(SampleDocument document) => "d:1";

    /// <inheritdoc />
    public bool IsOpen(SampleDocument document) => true;

    /// <inheritdoc />
    public SampleDocument GetHostDocument(SampleDocument document) => document;

    /// <inheritdoc />
    public SampleDocument? GetDocument(object value) => null;

    /// <inheritdoc />
    public bool IsApplicationObject(object value) => false;

    /// <inheritdoc />
    public SampleDocument? FindEventDocument(EventArgs eventArgs) => null;

    /// <inheritdoc />
    public object FindPathStart(string name, SampleDocument? document) => _object;

    /// <inheritdoc />
    public string? GetPathStart(object value) => value is SampleDocument ? "Document" : GetElementId(value)?.ToString(CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public object GetItemSource(object value) => value;

    /// <inheritdoc />
    public long? GetElementId(object value) => (value as SampleElement)?.Properties.ElementId;

    /// <inheritdoc />
    public string? GetIdentity(object value, SampleDocument? document) => GetPathStart(value);

    /// <inheritdoc />
    public string GetElementName(object element) => ((SampleElement)element).Name;

    /// <inheritdoc />
    public object FindElement(SampleDocument elementDocument, long elementId) => elementDocument.Elements[(int)elementId];

    /// <inheritdoc />
    public IReadOnlyList<object> GetParameters(object value) => [];

    /// <inheritdoc />
    public object? FindParameter(object value, string key) => null;

    /// <inheritdoc />
    public InspectedMember DescribeParameter(object parameter, object owner) => throw new NotSupportedException();

    /// <inheritdoc />
    public object ReadParameter(object parameter, UnitSystem unitSystem) => throw new NotSupportedException();

    /// <inheritdoc />
    public bool IsValid(object value) => true;

    /// <inheritdoc />
    public IReadOnlyList<ObjectAction> GetActions(object value, SampleDocument? document) => [];

    /// <inheritdoc />
    public string? GetRowText(Descriptor? descriptor) => null;

    /// <inheritdoc />
    public string? GetSummary(Descriptor? descriptor) => null;

    /// <inheritdoc />
    public (int Width, int Height)? GetImageSize(object value) => null;

    /// <inheritdoc />
    public PreviewKind? GetPreviewKind(Descriptor? descriptor) => null;

    /// <inheritdoc />
    public ObjectPreview? ReadPreview(Descriptor? descriptor, InspectedSource<SampleDocument> source, GetPreviewRequest request) => null;

    /// <inheritdoc />
    public ShapeModel? ReadShape(Descriptor? descriptor, object value) => null;

    /// <inheritdoc />
    public InspectedValue? ConvertValue(object value) => null;

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, SampleDocument? document, UnitSystem unitSystem) => null;

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(Descriptor? descriptor, SampleDocument? document, UnitSystem unitSystem) => null;

    /// <inheritdoc />
    public IReadOnlyList<QuantityValue>? ConvertCoordinates(object value, SampleDocument? document, UnitSystem unitSystem) => null;

    /// <inheritdoc />
    public ConvertNumberResult ConvertNumber(double value, SampleDocument? document, UnitSystem unitSystem) => throw new NotSupportedException();

    /// <inheritdoc />
    public bool IsColor(Type type) => false;

    /// <inheritdoc />
    public ArgumentKind GetArgumentKind(Type type) => ArgumentKind.Unsupported;

    /// <inheritdoc />
    public bool IsDocumentObject(Type type) => false;

    /// <inheritdoc />
    public object? ParseArgument(string text, Type type, SampleDocument? document) => null;

    /// <inheritdoc />
    public bool IsTransactionRequired(Exception exception) => false;

    /// <inheritdoc />
    public IReadOnlyList<string> RunInTransaction(SampleDocument document, string name, Func<bool> call)
    {
        call.Invoke();

        return [];
    }

    /// <inheritdoc />
    public bool TryWriteParameter(object parameter, string text, out string? reason) => throw new NotSupportedException();

    /// <inheritdoc />
    public int DeleteElements(SampleDocument document, IReadOnlyCollection<long> elementIds) => throw new NotSupportedException();
}
