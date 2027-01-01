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
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Gallery.Emulators;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Windows;

/// <summary>
///     Represents the options of <see cref="MainWindow" />.
/// </summary>
/// <param name="window">The window with the emulated Revit.</param>
internal sealed partial class MainWindowPageViewModel(EmulatedWindow window) : ObservableObject
{
    /// <summary>
    ///     Gets the years of the supported versions of Revit.
    /// </summary>
    public static IReadOnlyList<int> RevitVersions => EmulatedAddin.RevitVersions;

    /// <summary>
    ///     Gets the sizes of the model.
    /// </summary>
    public static IReadOnlyList<ModelSize> ModelSizes { get; } = Enum.GetValues<ModelSize>();

    /// <summary>
    ///     Gets the sections of the window.
    /// </summary>
    public static IReadOnlyList<Section> Sections { get; } = Enum.GetValues<Section>();

    /// <summary>
    ///     Gets the names of the categories.
    /// </summary>
    public static IReadOnlyList<string> Categories { get; } = [.. SampleCategory.All.Select(static category => category.Name)];

    /// <summary>
    ///     Gets or sets the year of the emulated Revit.
    /// </summary>
    [ObservableProperty]
    public partial int RevitVersion { get; set; } = RevitVersions[^1];

    /// <summary>
    ///     Gets or sets the size of the open model.
    /// </summary>
    [ObservableProperty]
    public partial ModelSize ModelSize { get; set; } = ModelSize.Medium;

    /// <summary>
    ///     Gets or sets the section that the window shows.
    /// </summary>
    [ObservableProperty]
    public partial Section Section { get; set; }

    /// <summary>
    ///     Gets or sets the category of the opened elements.
    /// </summary>
    [ObservableProperty]
    public partial string Category { get; set; } = "Walls";

    /// <summary>
    ///     Gets or sets a value indicating whether the window opens the comparison of all elements in the category, not only the first element.
    /// </summary>
    [ObservableProperty]
    public partial bool HasAllElements { get; set; }

    /// <summary>
    ///     Gets or sets the longest time in which Revit reads a member, in milliseconds.
    /// </summary>
    [ObservableProperty]
    public partial double MemberDelay { get; set; }

    partial void OnMemberDelayChanged(double value)
    {
        window.MemberDelay = new MemberDelay { Maximum = TimeSpan.FromMilliseconds(value) };
    }

    [RelayCommand]
    private Task ShowSectionAsync()
    {
        return window.ShowSectionAsync(RevitVersion, ModelSize, Section);
    }

    [RelayCommand]
    private Task ShowElementsAsync()
    {
        return window.ShowElementsAsync(RevitVersion, ModelSize, Category, HasAllElements ? int.MaxValue : 1);
    }
}
