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
using Autodesk.Revit.Exceptions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>A parameter of an element.</summary>
public class Parameter : APIObject
{
    internal readonly SampleParameter m_proxy;

    internal Parameter(SampleParameter record)
    {
        m_proxy = record;
    }

    public ElementId Id => m_proxy.Id;
    public Element Element => m_proxy.Element?.Object!;
    public Definition Definition => m_proxy.Element is { IsDeleted: true } ? throw new InvalidObjectException() : new InternalDefinition(m_proxy);
    public Guid GUID => m_proxy.Guid ?? throw new InvalidOperationException("This parameter is not a shared parameter.");
    public bool HasValue => m_proxy.ValueText is not null;
    public bool IsShared => m_proxy.Guid is not null;
    public bool UserModifiable => m_proxy.Element is not null;
    public StorageType StorageType => m_proxy.StorageType;
    public override bool IsReadOnly => m_proxy.IsReadOnly;
    public double AsDouble() => m_proxy.Value is SampleQuantity quantity ? quantity.InternalValue : 0;
    public int AsInteger() => m_proxy.Value is int number ? number : 0;
    public string? AsString() => m_proxy.Value as string;
    public string? AsValueString() => m_proxy.ValueText;
    public ForgeTypeId GetUnitTypeId() => m_proxy.Value is SampleQuantity { Kind: var kind } ? m_proxy.Element!.Document.Units.GetUnit(kind).UnitTypeId : throw new InvalidOperationException("The parameter does not have a value with units.");
    public bool Set(string value) => m_proxy.Write(StorageType.String, value);
    public bool Set(int value) => m_proxy.Write(StorageType.Integer, value);
    public bool Set(double value) => m_proxy.Write(StorageType.Double, m_proxy.Value is SampleQuantity quantity ? quantity with { InternalValue = value } : value);
    public bool Set(ElementId value) => m_proxy.Write(StorageType.ElementId, m_proxy.Element?.Document.FindElement(value.Value));

    public ElementId AsElementId() => m_proxy.Value switch
    {
        SampleElement element => element.ObjectId,
        SampleCategory category => new ElementId(category.Identifier),
        _ => ElementId.InvalidElementId
    };

    public bool ClearValue() => false;

    public bool SetValueString(string valueString)
    {
        if (m_proxy.Options is { } options)
        {
            return Array.IndexOf(options, valueString) is var index and >= 0 && Set(index);
        }

        return m_proxy.Value is SampleQuantity { Kind: var kind }
               && m_proxy.Element!.Document.Units.TryParse(valueString, ProjectUnits.GetSpec(kind), out var value)
               && Set(value);
    }
}

/// <summary>The value of a parameter without its element.</summary>
public class EvaluatedParameter : IDisposable
{
    internal readonly SampleParameter m_proxy;

    internal EvaluatedParameter(SampleParameter record)
    {
        m_proxy = record;
    }

    public InternalDefinition Definition => new(m_proxy);
    public StorageType StorageType => m_proxy.StorageType;
    public bool HasValue => m_proxy.ValueText is not null;
    public string? AsValueString(Document doc) => m_proxy.ValueText;
    public string? AsValueString(Document doc, FormatOptions options) => m_proxy.ValueText;
    public void Dispose() { }
}

/// <summary>The name and the type of a parameter.</summary>
public abstract class Definition
{
    internal readonly SampleParameter m_proxy;

    private protected Definition(SampleParameter record)
    {
        m_proxy = record;
    }

    public string Name => m_proxy.Name;
    public ForgeTypeId GetDataType() => m_proxy.DataType;
    public ForgeTypeId GetGroupTypeId() => ParameterGroup.GetTypeId(m_proxy.Group);
}

/// <summary>The definition of a parameter in a document.</summary>
public class InternalDefinition : Definition
{
    internal InternalDefinition(SampleParameter record) : base(record)
    {
    }

    public ElementId Id => m_proxy.Id;
    public BuiltInParameter BuiltInParameter => m_proxy.Identifier ?? BuiltInParameter.INVALID;
    public bool Visible => m_proxy.IsVisible;
}

/// <summary>The parameters of an element.</summary>
public class ParameterSet : APIObject, IEnumerable
{
    internal readonly IReadOnlyList<SampleParameter> m_proxy;

    internal ParameterSet(IReadOnlyList<SampleParameter> parameters)
    {
        m_proxy = parameters;
    }

    public int Size => m_proxy.Count;
    public bool IsEmpty => Size == 0;
    public IEnumerator GetEnumerator() => m_proxy.Select(static parameter => parameter.Object).GetEnumerator();
}

/// <summary>The parameters of an element with their names.</summary>
public class ParameterMap : APIObject, IEnumerable
{
    internal readonly IReadOnlyList<SampleParameter> m_proxy;

    internal ParameterMap(IReadOnlyList<SampleParameter> parameters)
    {
        m_proxy = parameters;
    }

    public int Size => m_proxy.Count;
    public bool IsEmpty => Size == 0;
    public bool Contains(string key) => m_proxy.Any(parameter => parameter.Name == key);
    public IEnumerator GetEnumerator() => m_proxy.Select(static parameter => parameter.Object).GetEnumerator();
}
