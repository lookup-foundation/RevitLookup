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

using System.Buffers.Binary;
using System.Globalization;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Creates the numbers that vary the sample.
/// </summary>
/// <remarks>The same text gives the same number in every run and on every computer.</remarks>
internal static class StableHash
{
    private const string IfcCharacters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_$";
    private const int IfcGuidLength = 22;

    /// <summary>
    ///     Computes the FNV-1a hash of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The hash.</returns>
    public static uint Compute(string text)
    {
        return text.Aggregate(2166136261, static (hash, letter) => unchecked((hash ^ letter) * 16777619));
    }

    /// <summary>
    ///     Creates a GUID from a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The GUID in the form of version 4.</returns>
    public static string CreateGuid(string text)
    {
        var first = Compute(text);
        var second = Compute($"{text}:2");
        var third = Compute($"{text}:3");

        return string.Create(CultureInfo.InvariantCulture, $"{first:x8}-{second >> 16:x4}-4{second & 0xfff:x3}-9{third >> 20:x3}-{Compute($"{text}:4"):x8}{third & 0xffff:x4}");
    }

    /// <summary>
    ///     Creates a GUID in the format of IFC from a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The 22 characters of the <see href="https://technical.buildingsmart.org/resources/ifcimplementationguidance/ifc-guid/">compressed GUID</see>.</returns>
    public static string CreateIfcGuid(string text)
    {
        var number = BinaryPrimitives.ReadUInt128BigEndian(Guid.Parse(CreateGuid(text)).ToByteArray(bigEndian: true));

        return string.Create(IfcGuidLength, number, static (characters, remainder) =>
        {
            for (var index = characters.Length - 1; index >= 0; index--)
            {
                characters[index] = IfcCharacters[(int)(remainder % (uint)IfcCharacters.Length)];
                remainder /= (uint)IfcCharacters.Length;
            }
        });
    }
}
