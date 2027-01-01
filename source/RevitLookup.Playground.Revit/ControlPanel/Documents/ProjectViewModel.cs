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
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.ControlPanel.Documents;

/// <summary>
///     Represents an open project that a person activates and closes.
/// </summary>
/// <param name="document">The document of the project.</param>
internal sealed partial class ProjectViewModel(SampleDocument document) : ObservableObject
{
    /// <summary>
    ///     Gets the document of the project.
    /// </summary>
    public SampleDocument Document => document;

    /// <summary>
    ///     Gets the name of the project.
    /// </summary>
    public string Name => document.Name;

    /// <summary>
    ///     Gets the size of the project.
    /// </summary>
    public ModelSize Size => document.Project.Size;

    /// <summary>
    ///     Gets the text about the size of the project.
    /// </summary>
    public string SizeText => Size is ModelSize.Empty ? "Empty project" : CountElements(Size);

    /// <summary>
    ///     Gets or sets a value indicating whether the project is the active document.
    /// </summary>
    [ObservableProperty]
    public partial bool IsActive { get; set; }

    /// <summary>
    ///     Returns the text with the number of the model elements in a project.
    /// </summary>
    /// <param name="size">The size of the project.</param>
    /// <returns>The text.</returns>
    public static string CountElements(ModelSize size)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{SampleCategory.GetModelElementCount(size):N0} elements");
    }
}
