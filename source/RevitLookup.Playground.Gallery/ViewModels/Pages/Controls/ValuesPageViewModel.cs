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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Revit.Model;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the values of the members with a template of RevitLookup.
/// </summary>
internal sealed partial class ValuesPageViewModel : ObservableObject
{
    /// <summary>
    ///     The width of the values beside the names in the narrowest list.
    /// </summary>
    public const double MinimumWidth = 80;

    /// <summary>
    ///     The place beside the names in the gallery window with its initial size.
    /// </summary>
    public const double MaximumWidth = 424;

    private static readonly RelayCommand OpenCommand = new(static () => { });

    /// <summary>
    ///     Initializes a new instance of the <see cref="ValuesPageViewModel" /> class.
    /// </summary>
    /// <param name="desktop">The emulated Revit with the identifiers.</param>
    public ValuesPageViewModel(EmulatedDesktop desktop)
    {
        var typeIds = desktop.Addin.Revit.Session.Identifiers.Classes
            .Where(static identifierClass => identifierClass.Name.EndsWith("TypeId", StringComparison.Ordinal))
            .SelectMany(static identifierClass => identifierClass.Identifiers)
            .Where(static identifier => identifier is { Label.Length: > 0, Value.Length: > 0 })
            .OrderBy(static identifier => identifier.Label!.Length + identifier.Value!.Length)
            .Select(static identifier => SampleValues.ForgeTypeId(identifier.Value!, identifier.Label!))
            .ToArray();

        Members =
        [
            Create(new BooleanValue { Value = true, Text = "true" }),
            Create(new BooleanValue { Value = false, Text = "false" }),
            Create(typeIds[0]),
            Create(typeIds[^1]),
            Create(SampleValues.InvalidElementId),
            Create(new CollectionValue { ObjectId = string.Empty, ItemCount = 0, FirstItems = [], Text = "0 items" }),
            Create(SampleValues.NoReturnValue),
            Create(new ImageValue { ObjectId = string.Empty, WidthPixels = 128, HeightPixels = 128, Text = "128 x 128" }),
            Create(value: null, MemberState.Disabled),
            Create(value: null, MemberState.ArgumentsRequired),
            Create(value: null, MemberState.UnknownFutureValue)
        ];
    }

    /// <summary>
    ///     Gets the values of the members.
    /// </summary>
    public IReadOnlyList<MemberContent> Members { get; }

    /// <summary>
    ///     Gets or sets the width of the column with the values.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = MaximumWidth;

    /// <summary>
    ///     Gets the XAML of a value with the selected width.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("ContentControl", [("Width", $"{Width}"), ("Content", "{Binding Converter={x:Static values:ContentConverters.Member}}")]);

    private static MemberContent Create(InspectedValue? value, MemberState state = MemberState.Evaluated)
    {
        var member = new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = value?.GetType().Name ?? $"{state}",
            DeclaringType = string.Empty,
            ReturnType = string.Empty,
            CanWrite = false,
            State = state,
            Value = value
        };

        return new MemberContent(member, OpenCommand, DecimalDigitCount: null);
    }
}
