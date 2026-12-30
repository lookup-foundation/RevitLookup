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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents a project that a person opens, activates, and closes.
/// </summary>
/// <param name="commandName">The name of the command that opens the project.</param>
internal sealed partial class ProjectViewModel(string commandName) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the open project, or the name of the command that opens it.
    /// </summary>
    public string Name => DocumentName ?? commandName;

    /// <summary>
    ///     Gets the size of the project, or <see langword="null" /> if the project is closed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen), nameof(SizeText), nameof(StateText))]
    public partial ModelSize? Size { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the project is the active document.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial bool IsActive { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the project is open.
    /// </summary>
    public bool IsOpen => Size is not null;

    /// <summary>
    ///     Gets the text about the size of the open project.
    /// </summary>
    public string SizeText => Size switch
    {
        null => string.Empty,
        ModelSize.Empty => "Empty project",
        { } size => CountElements(size)
    };

    /// <summary>
    ///     Gets the text about the size and the state of the open project.
    /// </summary>
    public string StateText => IsActive ? $"{SizeText}, active" : SizeText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name))]
    private partial string? DocumentName { get; set; }

    /// <summary>
    ///     Returns the text with the number of the model elements in a project.
    /// </summary>
    /// <param name="size">The size of the project.</param>
    /// <returns>The text.</returns>
    public static string CountElements(ModelSize size)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{SampleCategory.GetModelElementCount(size):N0} elements");
    }

    /// <summary>
    ///     Shows the state of a document.
    /// </summary>
    /// <param name="document">The open document, or <see langword="null" /> if the project is closed.</param>
    /// <param name="size">The size of the document.</param>
    /// <param name="isActive"><see langword="true" /> if the document is active; otherwise, <see langword="false" />.</param>
    public void Update(SampleDocument? document, ModelSize size, bool isActive)
    {
        DocumentName = document?.Name;
        Size = document is null ? null : size;
        IsActive = isActive;
    }
}
