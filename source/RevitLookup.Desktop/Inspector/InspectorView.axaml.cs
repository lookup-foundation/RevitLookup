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
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Navigation;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the view of the open object with the path that leads to it.
/// </summary>
internal sealed partial class InspectorView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="InspectorView" /> class.
    /// </summary>
    public InspectorView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        base.OnKeyDown(eventArgs);

        if (eventArgs is { Handled: false, Key: Key.Back, KeyModifiers: KeyModifiers.None } && DataContext is InspectorViewModel { HasPath: true } inspector)
        {
            inspector.GoBackCommand.Execute(null);
            eventArgs.Handled = true;
        }
    }

    private void OnPathItemClicked(object? sender, BreadcrumbBarItemClickedEventArgs eventArgs)
    {
        ((InspectorViewModel)DataContext!).GoTo((InspectorStep)eventArgs.Item!);
    }
}
