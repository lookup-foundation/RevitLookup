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
using Avalonia.Styling;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the window with the commands, the document, and the settings of the emulated Revit.
/// </summary>
internal sealed partial class ControlPanelWindow : Window
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ControlPanelWindow" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public ControlPanelWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ControlPanelWindow" /> class.
    /// </summary>
    /// <param name="viewModel">The view model of the window.</param>
    public ControlPanelWindow(ControlPanelViewModel viewModel) : this()
    {
        DataContext = viewModel;

        // The application requests no theme and has the theme of the operating system
        var application = Application.Current!;
        application.ActualThemeVariantChanged += OnApplicationThemeChanged;
        Closed += (_, _) => application.ActualThemeVariantChanged -= OnApplicationThemeChanged;
        UpdateSystemTheme();

        void OnApplicationThemeChanged(object? sender, EventArgs eventArgs) => UpdateSystemTheme();

        void UpdateSystemTheme() => viewModel.Revit.SystemTheme = application.ActualThemeVariant == ThemeVariant.Dark ? RevitTheme.Dark : RevitTheme.Light;
    }
}
