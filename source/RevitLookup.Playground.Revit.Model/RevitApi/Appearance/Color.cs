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

namespace Autodesk.Revit.DB;

/// <summary>A color of a material, a category, or a pattern.</summary>
public class Color
{
    internal readonly byte[]? m_proxy;

    public Color(byte red, byte green, byte blue)
    {
        m_proxy = [red, green, blue];
    }

    internal Color(string? hex)
    {
        m_proxy = hex is null ? null : Convert.FromHexString(hex.AsSpan(1));
    }

    public static Color InvalidColorValue => new(hex: null);
    public bool IsValid => m_proxy is not null;
    public byte Red => GetComponent(0);
    public byte Green => GetComponent(1);
    public byte Blue => GetComponent(2);

    private byte GetComponent(int index)
    {
        return m_proxy?[index] ?? throw new Exceptions.InvalidOperationException("The color is not valid.");
    }
}
