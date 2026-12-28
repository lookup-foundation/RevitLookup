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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Profiler;

/// <summary>
///     Represents the time and the memory of the evaluated members.
/// </summary>
internal sealed partial class ProfilerView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ProfilerView" /> class.
    /// </summary>
    public ProfilerView()
    {
        InitializeComponent();
        Table.AddHandler(KeyDownEvent, OnTableKeyDownPreview, RoutingStrategies.Tunnel);
    }

    private void FindMember()
    {
        (DataContext as ProfilerViewModel)?.FindCommand.Execute(null);
    }

    private void OnTableTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Visual source && source.FindAncestorOfType<DataGridRow>(includeSelf: true) is not null)
        {
            FindMember();
        }
    }

    // The table selects the next row with Enter
    private void OnTableKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs is { Key: Key.Enter, KeyModifiers: KeyModifiers.None })
        {
            FindMember();
            eventArgs.Handled = true;
        }
    }
}
