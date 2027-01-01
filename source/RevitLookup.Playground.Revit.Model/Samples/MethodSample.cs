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

using System.Diagnostics.CodeAnalysis;
using Bogus;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace Autodesk.Revit.Samples;

/// <summary>The methods that RevitLookup calls automatically, on demand, or never.</summary>
public class MethodSample : FieldSample
{
    internal static readonly ElementId DuctId = new(1L);
    internal static readonly ElementId FlexDuctId = new(3L);

    private readonly SampleSession m_proxy;
    private readonly double _ductLength;
    private readonly double _flexDuctLength;

    internal MethodSample(string name, Faker faker, SampleSession session) : base(name, faker)
    {
        m_proxy = session;
        _ductLength = faker.Random.Int(5, 20);
        _flexDuctLength = faker.Random.Int(1, 5);
    }

    public int CallCount { get; internal set; }

    public string GetText()
    {
        return Text;
    }

    public string? GetMissingText()
    {
        return null;
    }

    public static string GetStaticText()
    {
        return StaticField;
    }

    public void ResetCallCount()
    {
        CallCount = 0;
    }

    public int GetDeferredNumber()
    {
        return ++CallCount;
    }

    public string GetDisabledText()
    {
        return Text;
    }

    public DayOfWeek GetNextDay(DayOfWeek day)
    {
        return (DayOfWeek)(((int)day + 1) % 7);
    }

    public double Add(double first, double second)
    {
        return first + second;
    }

    public string Repeat(string text, int count = 2, bool isUpperCase = false)
    {
        return string.Concat(Enumerable.Repeat(isUpperCase ? text.ToUpperInvariant() : text, count));
    }

    public XYZ Move(XYZ point, XYZ distance)
    {
        return point + distance;
    }

    public string GetViewTitle(View view)
    {
        return view.Title;
    }

    public int CountCurves(IList<Curve> curves)
    {
        return curves.Count;
    }

    public T? FindValue<T>(string name) where T : class
    {
        return null;
    }

    public T? CreateValue<T>()
    {
        return default;
    }

    public bool TryGetText([NotNullWhen(true)] out string? text)
    {
        text = Text;
        return true;
    }

    public int CountElements(ICollection<ElementId> elementIds)
    {
        return elementIds.Count;
    }

    public string GetTextSlowly()
    {
        m_proxy.Wait(TimeSpan.FromSeconds(1));
        return Text;
    }

    public double GetSegmentLength(ElementId segmentId)
    {
        return segmentId == DuctId ? _ductLength
            : segmentId == FlexDuctId ? _flexDuctLength
            : throw new Revit.Exceptions.ArgumentException("The ElementId segmentId does not correspond to a valid section segment member.");
    }

    public string GetTextWithException()
    {
        throw new Revit.Exceptions.InvalidOperationException("The sample throws this exception in each call. The message has a second sentence, because a real message of Revit often describes the reason and the solution.");
    }
}
