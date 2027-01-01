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
using RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

namespace RevitLookup.Playground.Gallery.Views.Pages.Controls;

/// <summary>
///     Represents the page of <see cref="RevitLookup.Desktop.Inspector.Comparison.Distributions.ValueSummaryView" /> and <see cref="RevitLookup.Desktop.Inspector.Comparison.Table.ObjectTableView" />.
/// </summary>
internal sealed partial class ValueSummaryPage : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ValueSummaryPage" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public ValueSummaryPage()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ValueSummaryPage" /> class with a view model.
    /// </summary>
    /// <param name="viewModel">The options of the examples.</param>
    public ValueSummaryPage(ValueSummaryPageViewModel viewModel) : this()
    {
        DataContext = viewModel;
        viewModel.LoadCommand.Execute(null);
    }
}
