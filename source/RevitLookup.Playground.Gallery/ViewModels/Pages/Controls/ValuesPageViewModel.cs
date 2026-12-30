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

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the values of the members with a template of RevitLookup.
/// </summary>
/// <param name="desktop">The emulated Revit with the objects.</param>
internal sealed partial class ValuesPageViewModel(EmulatedDesktop desktop) : ObservableObject
{
    /// <summary>
    ///     The width of the values beside the names in the narrowest list.
    /// </summary>
    public const double MinimumWidth = 80;

    /// <summary>
    ///     The width where the longest value fits.
    /// </summary>
    public const double MaximumWidth = 362;

    private static readonly RelayCommand OpenCommand = new(static () => { });

    /// <summary>
    ///     Gets the values of the members.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<MemberContent> Members { get; private set; } = [];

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

    [RelayCommand]
    private async Task LoadAsync()
    {
        var document = await desktop.OpenAsync("Document");
        var wall = $"{desktop.Addin.Revit.Session.Document!.Walls[0].Id}";
        var definition = $"{wall}.GetOrderedParameters()[19].Definition";

        InspectedMember[] members =
        [
            await ReadAsync(wall, "IsValidObject"),
            await ReadAsync(wall, "Pinned"),
            await ReadAsync(definition, "GetDataType"),
            await ReadAsync(definition, "GetGroupTypeId"),
            await ReadAsync(wall, "GroupId"),
            await ReadAsync(wall, "GetStackedWallMemberIds"),
            await desktop.Reader.EvaluateAsync(document.ObjectId, await FindAsync(document.ObjectId, "Regenerate"), [], isInTransaction: true, CancellationToken.None),
            await ReadAsync("Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]", "Image"),
            await ReadAsync(wall, "Dispose"),
            await ReadAsync(wall, "Rotate")
        ];

        // A state of a later protocol
        Members = [.. members.Append(members[0] with { State = MemberState.UnknownFutureValue }).Select(static member => new MemberContent(member, OpenCommand, DecimalDigitCount: null))];
    }

    private async Task<InspectedMember> ReadAsync(string path, string memberName)
    {
        var item = await desktop.OpenAsync(path);
        var member = await FindAsync(item.ObjectId, memberName);

        return member.State is MemberState.Pending ? (await desktop.Reader.ReadAsync(item.ObjectId, [member.Path], CancellationToken.None))[0] : member;
    }

    private async Task<InspectedMember> FindAsync(string objectId, string memberName)
    {
        return (await desktop.Reader.GetMembersAsync(objectId, CancellationToken.None)).First(member => member.Name == memberName);
    }
}
