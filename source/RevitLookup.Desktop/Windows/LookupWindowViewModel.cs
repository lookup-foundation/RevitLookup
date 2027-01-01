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
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.About.Updates;
using RevitLookup.Desktop.Sections.Reference.Elements;
using RevitLookup.Desktop.Sections.Workspace;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Represents a window with its sections.
/// </summary>
internal sealed partial class LookupWindowViewModel : ObservableObject, IDisposable
{
    private readonly IReadOnlyDictionary<Section, SectionViewModel> _sections;
    private readonly SettingsFile<GeneralSettings> _settings;
    private readonly UpdateMonitor _updateMonitor;
    private readonly IWindowService _windowService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LookupWindowViewModel" /> class.
    /// </summary>
    /// <param name="sections">The sections of the window.</param>
    /// <param name="bottomPanel">The panel below the sections.</param>
    /// <param name="elements">The elements that the section Reference finds.</param>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the version and the documents of Revit.</param>
    /// <param name="waitTimer">The time during which a dialog or a command blocks Revit.</param>
    /// <param name="settings">The settings with the background and the sticky lines.</param>
    /// <param name="updateMonitor">The update of RevitLookup.</param>
    /// <param name="windowService">The service that opens a new window.</param>
    public LookupWindowViewModel(IEnumerable<SectionViewModel> sections, BottomPanelViewModel bottomPanel, ElementsViewModel elements, WindowDocument document, RevitSession session, RevitWaitTimer waitTimer, SettingsFile<GeneralSettings> settings, UpdateMonitor updateMonitor, IWindowService windowService)
    {
        _sections = sections.ToDictionary(section => section.Section);
        _settings = settings;
        _updateMonitor = updateMonitor;
        _windowService = windowService;

        Document = document;
        Title = new WindowTitle(document, session);
        BottomPanel = bottomPanel;
        UpdateInspector();
        WaitTimer = waitTimer;
        GetWorkspace(Section.Model).Explorer.SelectionTracker.PropertyChanged += OnSelectionTrackerPropertyChanged;
        GetWorkspace(Section.Model).Explorer.Navigator.SectionFound += OnNavigatorSectionFound;
        GetWorkspace(Section.Application).Explorer.Navigator.SectionFound += OnNavigatorSectionFound;
        bottomPanel.Events.TargetsOpened += OnTargetsOpened;
        elements.IdentifiersFound += OnIdentifiersFound;

        foreach (var section in _sections.Values)
        {
            section.PropertyChanged += OnSectionPropertyChanged;
        }

        settings.Changed += OnSettingsChanged;
        updateMonitor.StateChanged += OnUpdateStateChanged;
    }

    /// <summary>
    ///     Gets or sets the visible section.
    /// </summary>
    [ObservableProperty]
    public partial Section Section { get; set; }

    /// <summary>
    ///     Gets the document of the window.
    /// </summary>
    public WindowDocument Document { get; }

    /// <summary>
    ///     Gets the title of the window in the taskbar.
    /// </summary>
    public WindowTitle Title { get; }

    /// <summary>
    ///     Gets a value indicating whether a person opened the window from another one, and no command of Revit changes its content.
    /// </summary>
    public bool IsPinned { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the section Model shows each new selection in the document of the window.
    /// </summary>
    public bool IsFollowing => GetWorkspace(Section.Model).Explorer.SelectionTracker.IsFollowing;

    /// <summary>
    ///     Gets a value indicating whether an update of RevitLookup waits for a decision of a person.
    /// </summary>
    public bool HasUpdate => _updateMonitor.OfferedRelease is not null;

    /// <summary>
    ///     Gets the tooltip of the section About while <see cref="HasUpdate" /> is <see langword="true" />.
    /// </summary>
    public string? UpdateTip => _updateMonitor.OfferedRelease is { } release ? $"About: version {release.Version} is available" : null;

    /// <summary>
    ///     Gets the time during which a dialog or a command blocks Revit.
    /// </summary>
    public RevitWaitTimer WaitTimer { get; }

    /// <summary>
    ///     Gets the panel below the sections.
    /// </summary>
    public BottomPanelViewModel BottomPanel { get; }

    /// <summary>
    ///     Gets the background behind the islands.
    /// </summary>
    public WindowBackground Background => _settings.Current.Background;

    /// <summary>
    ///     Gets a value indicating whether the parents and the groups of the first visible row remain at the top of the trees and the lists.
    /// </summary>
    public bool HasStickyLines => _settings.Current.HasStickyLines;

    /// <summary>
    ///     Gets the maximum number of parents at the top of a tree.
    /// </summary>
    public int MaxStickyLineCount => _settings.Current.MaxStickyLineCount;

    /// <summary>
    ///     Gets the tree of the visible section, or <see langword="null" /> if the section has no tree.
    /// </summary>
    public ExplorerViewModel? Explorer => (_sections[Section] as WorkspaceViewModel)?.Explorer;

    /// <summary>
    ///     Opens the content that a command of Revit requests.
    /// </summary>
    /// <param name="request">The request. A request without objects opens the last content.</param>
    public void Open(WindowRequest request)
    {
        if (request.ObjectIds.Count > 0)
        {
            _ = GetWorkspace(Section.Model).Explorer.Navigator.OpenRequestedAsync(request.ObjectIds);
        }
    }

    /// <summary>
    ///     Pins the content of the window, which then ignores the commands and the selection of Revit.
    /// </summary>
    /// <remarks>A person can continue to follow the selection.</remarks>
    public void Pin()
    {
        IsPinned = true;
        Title.HasObjectName = true;
        GetWorkspace(Section.Model).Explorer.SelectionTracker.IsFollowing = false;
    }

    /// <summary>
    ///     Gets the state of a section.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <returns>The state of the section in this window.</returns>
    public SectionViewModel GetSection(Section section)
    {
        return _sections[section];
    }

    /// <summary>
    ///     Opens the content of another window.
    /// </summary>
    /// <param name="source">The window with the content.</param>
    public void CopyFrom(LookupWindowViewModel source)
    {
        Section = source.Section;
        _sections[Section].CopyFrom(source._sections[Section]);
    }

    /// <summary>
    ///     Reports to the sections that a person closed the window.
    /// </summary>
    public void OnClosed()
    {
        foreach (var section in _sections.Values)
        {
            section.OnWindowClosed();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Title.Dispose();
        _settings.Changed -= OnSettingsChanged;
        _updateMonitor.StateChanged -= OnUpdateStateChanged;
    }

    [RelayCommand]
    private void ShowSection(Section section)
    {
        Section = section;
    }

    [RelayCommand]
    private void OpenNewWindow()
    {
        _windowService.OpenWindow(this);
    }

    private WorkspaceViewModel GetWorkspace(Section section)
    {
        return (WorkspaceViewModel)_sections[section];
    }

    private void OnIdentifiersFound(object? sender, IdentifiersFoundEventArgs eventArgs)
    {
        Section = Section.Model;
        _ = Explorer?.Navigator.OpenAsync(eventArgs.ObjectIds);
    }

    private void OnNavigatorSectionFound(object? sender, SectionFoundEventArgs eventArgs)
    {
        Section = eventArgs.Section;
        var workspace = GetWorkspace(Section);

        if (eventArgs.Path is { } path)
        {
            workspace.Inspector.Open(path);
        }
        else if (workspace.Explorer.Navigator != sender)
        {
            _ = workspace.Explorer.Navigator.OpenAsync(eventArgs.ObjectIds);
        }
    }

    private void OnTargetsOpened(object? sender, InspectorTargetsEventArgs eventArgs)
    {
        Section = Section is Section.Application || !GetWorkspace(Section.Model).Explorer.HasDocument ? Section.Application : Section.Model;
        GetWorkspace(Section).Inspector.OpenPath(eventArgs.Targets);
    }

    private void UpdateInspector()
    {
        BottomPanel.IsAvailable = _sections[Section].HasInspector;
        BottomPanel.Inspector = _sections[Section].VisibleInspector;
        Title.Inspector = _sections[Section].VisibleInspector;
    }

    partial void OnSectionChanged(Section value)
    {
        UpdateInspector();
    }

    private void OnSectionPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(SectionViewModel.VisibleInspector) && sender == _sections[Section])
        {
            UpdateInspector();
        }
    }

    private void OnSelectionTrackerPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(RevitSelectionTracker.IsFollowing))
        {
            OnPropertyChanged(nameof(IsFollowing));
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(Background));
        OnPropertyChanged(nameof(HasStickyLines));
        OnPropertyChanged(nameof(MaxStickyLineCount));
    }

    private void OnUpdateStateChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(HasUpdate));
        OnPropertyChanged(nameof(UpdateTip));
    }
}
