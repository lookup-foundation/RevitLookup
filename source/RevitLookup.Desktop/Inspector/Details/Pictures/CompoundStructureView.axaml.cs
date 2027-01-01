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

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using RevitLookup.Desktop.Objects.Menus;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the view of the layers of a compound structure: the section and a row for each layer.
/// </summary>
internal sealed partial class CompoundStructureView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="CompoundStructureView" /> class.
    /// </summary>
    public CompoundStructureView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Gets or sets the command that opens the material of a layer. Its parameter is the <see cref="LayerItem" />.
    /// </summary>
    [GeneratedStyledProperty]
    public partial ICommand? MaterialCommand { get; set; }

    private void OnCopyMaterialClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = this.CopyAsync(((sender as Control)?.DataContext as LayerItem)?.Material);
    }
}
