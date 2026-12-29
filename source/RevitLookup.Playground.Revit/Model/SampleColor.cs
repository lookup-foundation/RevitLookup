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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Represents a color with the formats that its descriptor adds.
/// </summary>
internal sealed class SampleColor : SampleObject
{
    private const string TypeName = "Autodesk.Revit.DB.Color";

    private static readonly ApiType ColorType = new()
    {
        Name = TypeName,
        Members =
        [
            new ApiMember { Kind = MemberKind.Property, Name = "Red", ReturnType = "System.Byte" },
            new ApiMember { Kind = MemberKind.Property, Name = "Green", ReturnType = "System.Byte" },
            new ApiMember { Kind = MemberKind.Property, Name = "Blue", ReturnType = "System.Byte" },
            new ApiMember { Kind = MemberKind.Extension, Name = "HEX", ReturnType = "System.String" },
            new ApiMember { Kind = MemberKind.Extension, Name = "RGB", ReturnType = "System.String" }
        ]
    };

    private readonly int _rgb;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleColor" /> class.
    /// </summary>
    /// <param name="color">The value of the member that returns the color.</param>
    public SampleColor(ColorValue color) : base(TypeName, color.Text)
    {
        _rgb = int.Parse(color.Hex.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        Definition = ColorType;
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        var (red, green, blue) = (_rgb >> 16, (_rgb >> 8) & 0xFF, _rgb & 0xFF);

        return memberName switch
        {
            "Red" => red,
            "Green" => green,
            "Blue" => blue,
            "HEX" => $"{_rgb:x6}",
            "RGB" => $"{red}, {green}, {blue}",
            _ => null
        };
    }
}
