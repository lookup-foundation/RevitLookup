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
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Playground.Gallery.Emulators;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the examples of <see cref="ValueSummaryView" /> and <see cref="ObjectTableView" />.
/// </summary>
/// <param name="desktop">The services of the window.</param>
/// <param name="table">The comparison with a column for each member.</param>
internal sealed partial class ValueSummaryPageViewModel(PageDesktop desktop, PageInspector table) : ObservableObject, IDisposable
{
    /// <summary>
    ///     Gets the XAML of the summary.
    /// </summary>
    public static string Xaml { get; } = XamlSnippet.WriteElement("distributions:ValueSummaryView", [("DataContext", "{Binding Member}")]);

    /// <summary>
    ///     Gets the members with different values, or an empty list until the connection to Revit.
    /// </summary>
    public IReadOnlyList<ComparedMemberRow> Members => [.. Step?.Rows.OfType<ComparedMemberRow>() ?? []];

    /// <summary>
    ///     Gets the comparison with a column for each member.
    /// </summary>
    public PageInspector Table => table;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Members))]
    private partial ComparisonStep? Step { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        Step?.Dispose();
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await desktop.ConnectAsync();
        Step = ChartForm.CreateStep(desktop.Services, ComparisonLayout.List);
        await Table.OpenCategoryAsync("Walls", ComparisonLayout.Table, cancellationToken);
    }
}
