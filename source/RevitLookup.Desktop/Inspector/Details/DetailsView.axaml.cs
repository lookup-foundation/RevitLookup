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

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the view of the pane at the right of the members.
/// </summary>
internal sealed partial class DetailsView : UserControl
{
    private DetailsViewModel? _details;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DetailsView" /> class.
    /// </summary>
    public DetailsView()
    {
        InitializeComponent();
        SelectedTextCopy.Attach(this);
    }

    /// <summary>
    ///     Gets or sets the command of the section for the object, which the pane shows above the facts.
    /// </summary>
    [GeneratedStyledProperty]
    public partial Control? ObjectCommand { get; set; }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _details?.PropertyChanged -= OnDetailsPropertyChanged;
        _details = DataContext as DetailsViewModel;
        _details?.PropertyChanged += OnDetailsPropertyChanged;
    }

    private void OnCopyMemberNameClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = this.CopyAsync(((sender as Control)?.DataContext as MemberRow)?.Name);
    }

    private void OnCopyMaterialClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = this.CopyAsync(((sender as Control)?.DataContext as LayerItem)?.Material);
    }

    private void OnDetailsPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(DetailsViewModel.Source))
        {
            Scroll.Offset = default;
        }
    }
}
