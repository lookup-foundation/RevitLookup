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
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the window that controls the emulated Revit.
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
        AddHandler(LosingFocusEvent, OnLosingFocus);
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

    // Avalonia clears the focus of a control that disappears, and WinUI moves it to the next control
    private void OnLosingFocus(object? sender, FocusChangingEventArgs eventArgs)
    {
        if (eventArgs is not { NewFocusedElement: null, OldFocusedElement: Control { IsEffectivelyVisible: false } control })
        {
            return;
        }

        var navigationMethod = control.Classes.Contains(":focus-visible") ? NavigationMethod.Tab : NavigationMethod.Pointer;

        Dispatcher.UIThread.Post(() =>
        {
            if (FocusManager!.GetFocusedElement() is not null || !control.IsAttachedToVisualTree())
            {
                return;
            }

            // As with the Tab key, the selected item of a list gets the focus
            var nextControl = FocusManager.FindNextElement(NavigationDirection.Next, new FindNextElementOptions { FocusedElement = control }) as Control;
            var list = nextControl?.FindAncestorOfType<SelectingItemsControl>();
            (list?.ContainerFromIndex(list.SelectedIndex) ?? nextControl)?.Focus(navigationMethod);
        });
    }
}
