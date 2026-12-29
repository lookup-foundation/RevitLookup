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
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="FactsView" />.
/// </summary>
internal sealed partial class FactsPageViewModel : ObservableObject
{
    /// <summary>
    ///     The width where the names and the values of the parameters fit.
    /// </summary>
    private const double ParametersWidth = 272;

    private const string ElementType = "Autodesk.Revit.DB.Element";

    private readonly IReadOnlyList<Fact> _parameters;
    private readonly IReadOnlyList<Fact> _members;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FactsPageViewModel" /> class.
    /// </summary>
    /// <param name="desktop">The emulated Revit with the parameters of a wall and the members of a class.</param>
    public FactsPageViewModel(EmulatedDesktop desktop)
    {
        var revit = desktop.Addin.Revit;
        var wall = revit.Session.Document!.GetElements("Walls")[0];

        _parameters = [.. wall.Parameters.Select(static parameter => new Fact { Name = parameter.Name, Text = parameter.ValueText ?? string.Empty })];
        _members =
        [
            .. revit.Catalog.GetHierarchy(ElementType)
                .SelectMany(static type => type.Members)
                .OrderByDescending(static member => member.ReturnType?.Length)
                .Take(_parameters.Count)
                .Select(static member => new Fact { Name = member.Name, Text = member.ReturnType })
        ];

        RowCount = _parameters.Count;
    }

    /// <summary>
    ///     Gets the number of the facts.
    /// </summary>
    public int MaximumRowCount => _parameters.Count;

    /// <summary>
    ///     Gets the width where the facts stop changing, or the width of the example if they change further.
    /// </summary>
    public double MaximumWidth => HasLongTexts ? ExampleWidth.Available : ParametersWidth;

    /// <summary>
    ///     Gets or sets the width of the facts.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = ParametersWidth;

    /// <summary>
    ///     Gets or sets the number of the visible facts.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Facts))]
    public partial double RowCount { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the facts are the longest names and types of the members in place of the parameters.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Facts), nameof(MaximumWidth))]
    public partial bool HasLongTexts { get; set; }

    /// <summary>
    ///     Gets the visible facts.
    /// </summary>
    public IReadOnlyList<Fact> Facts => [.. (HasLongTexts ? _members : _parameters).Take((int)RowCount)];

    /// <summary>
    ///     Gets the facts whose values Revit didn't return yet.
    /// </summary>
    public IReadOnlyList<Fact> PendingFacts => [.. _parameters.Take(3).Select(static fact => fact with { Text = null })];

    /// <summary>
    ///     Gets the XAML of the facts with the selected options.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("details:FactsView", [("Width", $"{Width}"), ("Facts", "{Binding Facts}")]);
}
