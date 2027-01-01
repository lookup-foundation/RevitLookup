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

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace RevitLookup.Desktop.BottomPanel.Events.Filters;

/// <summary>
///     Represents the list of the events that a person selects for the recording.
/// </summary>
internal sealed partial class EventFilterView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="EventFilterView" /> class.
    /// </summary>
    public EventFilterView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs eventArgs)
    {
        base.OnLoaded(eventArgs);

        SearchBox.Focus();
        (DataContext as EventFilterViewModel)?.LoadCommand.Execute(null);
    }
}
