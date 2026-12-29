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

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Represents the list of the RevitLookup window for a page that shows only one part of it.
/// </summary>
/// <param name="desktop">The services of the window.</param>
internal sealed partial class EmulatedInspector(EmulatedDesktop desktop) : ObservableObject, IDisposable
{
    private IServiceScope? _scope;

    /// <summary>
    ///     Gets the list with its commands, or <see langword="null" /> until the connection to Revit.
    /// </summary>
    [ObservableProperty]
    public partial InspectorViewModel? Inspector { get; private set; }

    /// <summary>
    ///     Gets the open object or set, or <see langword="null" /> until Revit returns the first one.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rows))]
    public partial InspectorStep? Step { get; private set; }

    /// <summary>
    ///     Gets the rows of the list.
    /// </summary>
    public IReadOnlyList<InspectorRow> Rows => Step?.Rows ?? [];

    /// <summary>
    ///     Gets the names of the categories with several elements.
    /// </summary>
    public IReadOnlyList<string> Categories => field ??= [.. SampleCategory.All.Select(static category => category.Name).Where(name => Document.GetElements(name).Count > 1)];

    private SampleDocument Document => desktop.Addin.Revit.Session.Document!;

    /// <summary>
    ///     Opens the comparison of the elements of a category.
    /// </summary>
    /// <param name="category">The name of the category.</param>
    /// <param name="layout">The layout of the comparison.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> of a later request, which replaces this one.</param>
    /// <returns>A task that represents the request.</returns>
    public Task OpenCategoryAsync(string category, ComparisonLayout layout, CancellationToken cancellationToken)
    {
        return OpenAsync(Document.GetElements(category), layout, cancellationToken);
    }

    /// <summary>
    ///     Opens an object with its members.
    /// </summary>
    /// <param name="item">The object of the emulated Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> of a later request, which replaces this one.</param>
    /// <returns>A task that represents the request.</returns>
    public Task OpenAsync(SampleObject item, CancellationToken cancellationToken)
    {
        return OpenAsync([item], ComparisonLayout.List, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _scope?.Dispose();
    }

    private async Task OpenAsync(IEnumerable<SampleObject> objects, ComparisonLayout layout, CancellationToken cancellationToken)
    {
        await desktop.ConnectAsync();

        var reader = desktop.Services.GetRequiredService<ObjectReader>();
        var openObjects = await Task.WhenAll(objects.Select(item => reader.OpenAsync(item.Key!, documentId: null, CancellationToken.None)));

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        Inspector ??= CreateInspector();
        Inspector.Comparison.Layout = layout;
        Inspector.Comparison.HasCommonValues = false;
        Inspector.Open([.. openObjects.Select(static item => item.ObjectId)]);
    }

    private InspectorViewModel CreateInspector()
    {
        _scope = desktop.Services.CreateScope();

        var inspector = _scope.ServiceProvider.GetRequiredService<InspectorViewModel>();
        inspector.Options.HasMethodsWithParameters = true;
        inspector.PropertyChanged += OnInspectorPropertyChanged;

        return inspector;
    }

    partial void OnStepChanged(InspectorStep? oldValue, InspectorStep? newValue)
    {
        oldValue?.PropertyChanged -= OnStepPropertyChanged;
        newValue?.PropertyChanged += OnStepPropertyChanged;
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(InspectorViewModel.CurrentStep))
        {
            Step = Inspector!.CurrentStep;
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(InspectorStep.Rows))
        {
            OnPropertyChanged(nameof(Rows));
        }
    }
}
