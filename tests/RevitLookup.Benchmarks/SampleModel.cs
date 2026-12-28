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

using System.Reflection;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Inspection;
using RevitLookup.Threading;

namespace RevitLookup.Benchmarks;

/// <summary>
///     Represents a document with one object.
/// </summary>
internal sealed class SampleDocument;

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
///     Represents a model with one document and without elements.
/// </summary>
internal sealed class SampleModel : IRevitModel<SampleDocument>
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
    public SampleDocument ActiveDocument { get; } = new();

    /// <inheritdoc />
    public SampleDocument FindDocument(string documentId) => ActiveDocument;

    /// <inheritdoc />
    public string GetDocumentId(SampleDocument document) => "d:1";

    /// <inheritdoc />
    public bool IsOpen(SampleDocument document) => true;

    /// <inheritdoc />
    public SampleDocument? GetDocument(object value) => null;

    /// <inheritdoc />
    public object FindPathStart(string name, SampleDocument? document) => _object;

    /// <inheritdoc />
    public string? GetPathStart(object value) => null;

    /// <inheritdoc />
    public long? GetElementId(object value) => null;

    /// <inheritdoc />
    public string GetElementName(object element) => string.Empty;

    /// <inheritdoc />
    public object? FindElement(SampleDocument document, long elementId) => null;

    /// <inheritdoc />
    public bool IsValid(object value) => true;

    /// <inheritdoc />
    public IReadOnlyList<ObjectAction> GetActions(object value, SampleDocument? document) => [];

    /// <inheritdoc />
    public PreviewKind? GetPreviewKind(Descriptor? descriptor) => null;

    /// <inheritdoc />
    public ObjectPreview? ReadPreview(Descriptor? descriptor, SampleDocument document) => null;

    /// <inheritdoc />
    public InspectedValue? ConvertValue(object value) => null;

    /// <inheritdoc />
    public QuantityValue? ConvertQuantity(double value, object owner, MemberInfo? member, SampleDocument? document) => null;

    /// <inheritdoc />
    public bool IsColor(Type type) => false;

    /// <inheritdoc />
    public object? ParseArgument(string text, Type type, SampleDocument? document) => null;

    /// <inheritdoc />
    public bool IsTransactionRequired(Exception exception) => false;

    /// <inheritdoc />
    public void RunInTransaction(SampleDocument document, string name, Func<bool> call) => call.Invoke();
}
