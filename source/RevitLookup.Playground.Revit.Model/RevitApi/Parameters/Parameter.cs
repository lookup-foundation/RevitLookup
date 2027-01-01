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
using RevitLookup.Playground.Revit.Model.Parameters;
using RevitLookup.Playground.Revit.Model.Units;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>A parameter of an element.</summary>
public class Parameter
{
    internal readonly SampleParameter m_proxy;

    internal Parameter(SampleParameter parameter)
    {
        m_proxy = parameter;
    }

    public ElementId Id => m_proxy.Id;
    public Element Element => m_proxy.Element?.Object!;
    public Definition Definition => m_proxy.Element is { IsDeleted: true } ? throw new InvalidObjectException() : new InternalDefinition(m_proxy);
    public Guid GUID => m_proxy.Guid ?? throw new InvalidOperationException("This parameter is not a shared parameter.");
    public bool IsShared => m_proxy.Guid is not null;
    public StorageType StorageType => m_proxy.StorageType;
    public bool IsReadOnly => m_proxy.IsReadOnly;

    public double AsDouble()
    {
        return m_proxy.Value is SampleQuantity quantity ? quantity.InternalValue : 0;
    }

    public string? AsString()
    {
        return m_proxy.Value as string;
    }

    public bool Set(string value)
    {
        return m_proxy.Write(StorageType.String, value);
    }

    public bool Set(int value)
    {
        return m_proxy.Write(StorageType.Integer, value);
    }

    public bool Set(double value)
    {
        return m_proxy.Write(StorageType.Double, m_proxy.Value is SampleQuantity quantity ? quantity with { InternalValue = value } : value);
    }

    public bool Set(ElementId value)
    {
        return m_proxy.Write(StorageType.ElementId, m_proxy.Element?.Document.FindElement(value.Value));
    }

    public ElementId AsElementId()
    {
        return m_proxy.Value switch
        {
            SampleElement element => element.ObjectId,
            SampleCategory category => new ElementId(category.Identifier),
            _ => ElementId.InvalidElementId
        };
    }

    public bool SetValueString(string valueString)
    {
        if (m_proxy.Options is { } options)
        {
            return Array.IndexOf(options, valueString) is var index and >= 0 && Set(index);
        }

        return m_proxy.Value is SampleQuantity { Kind: var kind }
               && m_proxy.Element!.Document.Units.TryParse(valueString, kind, out var value)
               && Set(value);
    }
}

/// <summary>The name and the type of a parameter.</summary>
public abstract class Definition
{
    internal readonly SampleParameter m_proxy;

    private protected Definition(SampleParameter parameter)
    {
        m_proxy = parameter;
    }

    public string Name => m_proxy.Name;

    public ForgeTypeId GetDataType()
    {
        return m_proxy.DataType;
    }

    public ForgeTypeId GetGroupTypeId()
    {
        return ParameterGroup.GetTypeId(m_proxy.Group);
    }
}

/// <summary>The definition of a parameter in a document.</summary>
public class InternalDefinition : Definition
{
    internal InternalDefinition(SampleParameter parameter) : base(parameter)
    {
    }

    public BuiltInParameter BuiltInParameter => m_proxy.Identifier ?? BuiltInParameter.INVALID;
}

/// <summary>The parameters of an element.</summary>
public class ParameterSet : IEnumerable
{
    internal readonly IReadOnlyList<SampleParameter> m_proxy;

    internal ParameterSet(IReadOnlyList<SampleParameter> parameters)
    {
        m_proxy = parameters;
    }

    public int Size => m_proxy.Count;

    public IEnumerator GetEnumerator()
    {
        return m_proxy.Select(static parameter => parameter.Object).GetEnumerator();
    }
}
