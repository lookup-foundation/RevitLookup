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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Navigation;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Represents the window with the section bar, the sections, the panel at the bottom, and the status bar.
/// </summary>
internal sealed partial class LookupWindow : Window
{
    private readonly IReadOnlyDictionary<Section, NavigationItem> _items;
    private readonly INavigationPageFactory? _viewFactory;
    private readonly LookupWindowViewModel? _viewModel;
    private readonly Dictionary<Section, Control> _views = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="LookupWindow" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public LookupWindow()
    {
        InitializeComponent();

        _items = SectionMenu.ItemsSource!
            .Concat(SectionMenu.FooterItemsSource!)
            .ToDictionary(item => (Section)item.Parameter!);
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LookupWindow" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="bottomPanel">The view of the panel at the bottom.</param>
    /// <param name="viewFactory">The factory of the sections.</param>
    /// <param name="dialogService">The dialogs of the window.</param>
    public LookupWindow(LookupWindowViewModel viewModel, BottomPanelView bottomPanel, INavigationPageFactory viewFactory, IContentDialogService dialogService) : this()
    {
        PanelIsland.Child = bottomPanel;
        DataContext = viewModel;
        _viewModel = viewModel;
        _viewFactory = viewFactory;
        dialogService.SetHost(DialogHost);

        ShowSection(viewModel.Section);
        ShowPanel(viewModel.BottomPanel);
        SectionMenu.PropertyChanged += OnSectionMenuPropertyChanged;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.BottomPanel.PropertyChanged += OnBottomPanelPropertyChanged;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        base.OnKeyDown(eventArgs);

        if (eventArgs.Handled || _viewModel is null)
        {
            return;
        }

        var section = _viewModel.GetSection(_viewModel.Section);
        var layout = FindLayout(_viewModel.Section);
        var part = PanelIsland.IsKeyboardFocusWithin ? SectionPart.BottomPanel : layout?.FocusedPart ?? SectionPart.Content;

        switch (eventArgs.KeyModifiers, eventArgs.Key)
        {
            case (KeyModifiers.Control, >= Key.D1 and <= Key.D7):
                _viewModel.Section = (Section)(eventArgs.Key - Key.D1);
                break;
            case (KeyModifiers.Control, Key.K):
                layout?.OpenLeftPaneSearch();
                break;
            case (KeyModifiers.Control, Key.F):
                layout?.FocusSearch();
                break;
            case (KeyModifiers.None, Key.F1) when section.FindDocumentationAsync(part) is not { IsCompletedSuccessfully: true, Result: null } and var search:
                _ = OpenPageAsync(search);
                break;
            case (KeyModifiers.None, Key.F4):
                layout?.ToggleRightPane();
                break;
            case (KeyModifiers.None, Key.F5):
                section.Refresh(part);
                break;
            case (KeyModifiers.None, Key.F6):
                _viewModel.Explorer?.SelectInRevitCommand.Execute(null);
                break;
            case (KeyModifiers.None, Key.F7):
                _viewModel.Explorer?.ShowInRevitCommand.Execute(null);
                break;
            case (KeyModifiers.None, Key.Escape) when (part is SectionPart.BottomPanel && _viewModel.BottomPanel.TryCancel()) || section.TryCancel(part):
                break;
            case (KeyModifiers.None, Key.Back):
                section.GoBack(part);
                break;
            case (KeyModifiers.Shift, Key.Enter):
                _viewModel.OpenNewWindowCommand.Execute(null);
                break;
            default:
                return;
        }

        eventArgs.Handled = true;
    }

    /// <inheritdoc />
    /// <remarks>The first letter starts the search of the half with the focus.</remarks>
    protected override void OnTextInput(TextInputEventArgs eventArgs)
    {
        base.OnTextInput(eventArgs);

        if (!eventArgs.Handled && !string.IsNullOrWhiteSpace(eventArgs.Text) && _viewModel is not null && FindLayout(_viewModel.Section) is { } layout)
        {
            eventArgs.Handled = layout.StartSearch(eventArgs.Text);
        }
    }

    private async Task OpenPageAsync(Task<Uri?> search)
    {
        if (await search is { } address)
        {
            await Launcher.LaunchUriAsync(address);
        }
    }

    private void OnSectionMenuPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.Property == NavigationMenu.SelectedItemProperty && eventArgs.NewValue is NavigationItem item)
        {
            _viewModel!.Section = (Section)item.Parameter!;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(LookupWindowViewModel.Section))
        {
            ShowSection(_viewModel!.Section);
        }
    }

    private void ShowSection(Section section)
    {
        if (!_views.ContainsKey(section))
        {
            var view = _viewFactory!.Create(_items[section].PageType!);
            _views.Add(section, view);
            SectionHost.Children.Add(view);
        }

        foreach (var (key, view) in _views)
        {
            view.IsVisible = key == section;
        }

        SectionMenu.SelectedItem = _items[section];
    }

    private SectionLayout? FindLayout(Section section)
    {
        return _views[section].GetVisualDescendants()
            .OfType<SectionLayout>()
            .FirstOrDefault(layout => layout.IsEffectivelyVisible);
    }
}
