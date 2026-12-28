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

using Avalonia.Data.Converters;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Contains the converters from the kinds of members to their icons.
/// </summary>
internal static class MemberIcons
{
    /// <summary>
    ///     Gets the converter from a member to the icon of its kind.
    /// </summary>
    public static IValueConverter MemberSymbol { get; } = new FuncValueConverter<InspectedMember, Symbol>(member => member is null ? default : FindIcon(member).Symbol);

    /// <summary>
    ///     Gets the converter from a member to the name of its kind.
    /// </summary>
    public static IValueConverter MemberName { get; } = new FuncValueConverter<InspectedMember, string?>(member => member is null ? null : FindIcon(member).Name);

    /// <summary>
    ///     Gets the converter from a kind to its icon.
    /// </summary>
    public static IValueConverter KindSymbol { get; } = new FuncValueConverter<MemberKind?, Symbol>(FindSymbol);

    /// <summary>
    ///     Gets the converter from a kind to a value indicating whether the kind has an icon.
    /// </summary>
    public static IValueConverter HasSymbol { get; } = new FuncValueConverter<MemberKind?, bool>(kind => kind is not (null or MemberKind.Parameter));

    private static (Symbol Symbol, string Name) FindIcon(InspectedMember member)
    {
        var isStatic = member.Has(MemberAttribute.Static);

        return member.Kind switch
        {
            MemberKind.Field => (Symbol.TagLock, "Field"),
            MemberKind.Property when member.Has(MemberAttribute.Private) => (Symbol.DocumentLock, "Non-public property"),
            MemberKind.Property when isStatic => (Symbol.ClipboardNote, "Static property"),
            MemberKind.Property => (FindSymbol(member.Kind), "Property"),
            MemberKind.Method when member.Has(MemberAttribute.Private) => (Symbol.TableLock, "Non-public method"),
            MemberKind.Method when isStatic => (Symbol.Box, "Static method"),
            MemberKind.Method => (FindSymbol(member.Kind), "Method"),
            MemberKind.Event => (FindSymbol(member.Kind), "Event"),
            MemberKind.Extension => (FindSymbol(member.Kind), "Extension: RevitLookup adds it to the members of the API"),
            MemberKind.Parameter => (FindSymbol(member.Kind), "Parameter"),
            _ => (FindSymbol(member.Kind), "Member")
        };
    }

    private static Symbol FindSymbol(MemberKind? kind)
    {
        return kind switch
        {
            MemberKind.Method => Symbol.Cube,
            MemberKind.Event => Symbol.Flash,
            MemberKind.Extension => Symbol.CubeArrowCurveDown,
            _ => Symbol.ClipboardBulletListLtr
        };
    }
}
