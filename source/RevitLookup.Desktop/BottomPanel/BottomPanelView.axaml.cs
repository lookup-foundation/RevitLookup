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
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using LookupFoundation.UI.Avalonia.Navigation;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.BottomPanel.Profiler;

namespace RevitLookup.Desktop.BottomPanel;

/// <summary>
///     Represents the panel at the bottom with the events or the profiler.
/// </summary>
/// <remarks>The profiler of each section has a separate view, therefore its table has the same position after the return to the section.</remarks>
internal sealed partial class BottomPanelView : UserControl
{
    private readonly INavigationPageFactory? _viewFactory;
    private BottomPanelViewModel? _viewModel;

    /// <summary>
    ///     Initializes a new instance of the <see cref="BottomPanelView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public BottomPanelView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="BottomPanelView" /> class.
    /// </summary>
    /// <param name="viewFactory">The factory of the views of the tabs.</param>
    public BottomPanelView(INavigationPageFactory viewFactory) : this()
    {
        _viewFactory = viewFactory;
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _viewModel?.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = DataContext as BottomPanelViewModel;
        _viewModel?.PropertyChanged += OnViewModelPropertyChanged;

        ShowContent(_viewModel?.Content);
    }

    private void ShowContent(ObservableObject? content)
    {
        if (Views.Children is [var previousView, ..] && previousView.DataContext?.GetType() != content?.GetType())
        {
            RemoveViews();
        }

        if (content is not null && Views.Children.All(view => view.DataContext != content))
        {
            var view = _viewFactory!.Create(content is EventsViewModel ? typeof(EventsView) : typeof(ProfilerView));
            view.DataContext = content;
            Views.Children.Add(view);
        }

        foreach (var view in Views.Children)
        {
            view.IsVisible = view.DataContext == content;
        }
    }

    private void RemoveViews()
    {
        foreach (var view in Views.Children)
        {
            // A table selects rows of its view model until it has another context
            view.DataContext = null;
        }

        Views.Children.Clear();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(BottomPanelViewModel.Content))
        {
            ShowContent(_viewModel!.Content);
        }
    }
}
