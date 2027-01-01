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
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Explorer.OpenRows;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Sections.Workspace;

/// <summary>
///     Represents a section with a tree at the left and the members of the selected objects in the middle.
/// </summary>
internal abstract partial class WorkspaceViewModel : SectionViewModel
{
    private readonly IWindowService _windowService;
    private bool _isRefreshingList;

    /// <summary>
    ///     Initializes a new instance of the <see cref="WorkspaceViewModel" /> class.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="explorer">The tree with its search.</param>
    /// <param name="inspector">The open objects.</param>
    /// <param name="waitTimer">The time during which a dialog or a command blocks Revit.</param>
    /// <param name="windowService">The service that opens a new window.</param>
    protected WorkspaceViewModel(Section section, ExplorerViewModel explorer, InspectorViewModel inspector, RevitWaitTimer waitTimer, IWindowService windowService) : base(section)
    {
        _windowService = windowService;
        Explorer = explorer;
        Inspector = inspector;
        WaitTimer = waitTimer;

        explorer.PropertyChanged += OnExplorerPropertyChanged;
        explorer.ObjectPath.PropertyChanged += OnObjectPathPropertyChanged;
        explorer.RowSelection.PropertyChanged += OnRowSelectionPropertyChanged;
        explorer.RowSelection.OwnerFound += OnRowSelectionOwnerFound;
        explorer.Navigator.PropertyChanged += OnNavigatorPropertyChanged;
        explorer.Navigator.PathOpened += OnNavigatorPathOpened;
        inspector.PropertyChanged += OnInspectorPropertyChanged;
        inspector.Navigated += OnInspectorNavigated;
        inspector.DeletionStarted += OnInspectorDeletionStarted;
        inspector.SelectionSending += OnInspectorSelectionSending;
        inspector.Refreshed += OnInspectorRefreshed;
        inspector.NewWindowRequested += OnInspectorNewWindowRequested;
        inspector.BranchOpened += OnInspectorBranchOpened;
    }

    /// <summary>
    ///     Gets the tree with its search.
    /// </summary>
    public ExplorerViewModel Explorer { get; }

    /// <summary>
    ///     Gets the open objects.
    /// </summary>
    public InspectorViewModel Inspector { get; }

    /// <summary>
    ///     Gets the time during which a dialog or a command blocks Revit.
    /// </summary>
    public RevitWaitTimer WaitTimer { get; }

    /// <inheritdoc />
    public override bool HasInspector => true;

    /// <inheritdoc />
    public override InspectorViewModel? VisibleInspector => Explorer.HasDocument ? Inspector : null;

    /// <summary>
    ///     Gets a value indicating whether a request of the section waits for Revit.
    /// </summary>
    /// <remarks>During a pick, the requests of the list wait for the person, and the tree shows the pick.</remarks>
    public bool IsWaiting => Explorer.IsWaiting || (Inspector.IsWaiting && Explorer.SelectionTracker.ActivePick is null);

    private bool IsReadingList => Inspector.CurrentStep is { IsLoading: true } or ComparisonStep { IsReading: true };

    /// <summary>
    ///     Gets the number of the open objects that Revit didn't return to the tree.
    /// </summary>
    private int MissingCount => Explorer.ObjectPath.Branch is null ? Explorer.ObjectPath.ObjectIds.Count - Explorer.ObjectPath.SelectedObjects.Count : 0;

    /// <summary>
    ///     Gets the number of the open objects that the list shows without their values.
    /// </summary>
    private int UnreadableCount => Inspector.CurrentStep switch
    {
        { Failure: { } failure } => failure == InspectorFailure.Canceled ? 0 : Explorer.ObjectPath.ObjectIds.Count,
        ComparisonStep set => set.ComparedObjects.UnreadableCount,
        _ => 0
    };

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        var workspace = (WorkspaceViewModel)source;
        CopyFrom(workspace, [..workspace.Inspector.RequestedPath.Select(step => step.Target)]);
    }

    /// <inheritdoc />
    /// <remarks>If no object is open, the tree loads again.</remarks>
    public override void Refresh(SectionPart part)
    {
        if (part is SectionPart.LeftPane || Inspector.CurrentStep is null)
        {
            Explorer.RefreshCommand.Execute(null);
        }
        else
        {
            Inspector.Refresh();
        }
    }

    /// <inheritdoc />
    /// <remarks>If the part with the focus has nothing to cancel, another one cancels its operation.</remarks>
    public override bool TryCancel(SectionPart part)
    {
        if (Explorer.TryCancelCopying() || Inspector.TryCancelCopying())
        {
            return true;
        }

        if (Explorer.SelectionTracker.ActivePick is not null && (part is SectionPart.LeftPane || !Inspector.CanCancel))
        {
            Explorer.PickCommand.Cancel();

            return true;
        }

        if (!Inspector.CanCancel)
        {
            return false;
        }

        Inspector.Cancel();

        return true;
    }

    /// <inheritdoc />
    public override Uri? FindDocumentation(SectionPart part)
    {
        return part switch
        {
            SectionPart.LeftPane => Explorer.FindDocumentation(),
            SectionPart.Content => Inspector.FindDocumentation(),
            _ => null
        };
    }

    /// <inheritdoc />
    public override Task<Uri?> FindDocumentationAsync(SectionPart part)
    {
        return part is SectionPart.LeftPane ? Explorer.FindDocumentationAsync() : base.FindDocumentationAsync(part);
    }

    /// <inheritdoc />
    public override void GoBack(SectionPart part)
    {
        if (part is SectionPart.Content && Inspector.GoBackCommand.CanExecute(null))
        {
            Inspector.GoBackCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void OpenNewWindow()
    {
        _windowService.OpenWindow(this, workspace => workspace.CopyFrom(this));
    }

    private void CopyFrom(WorkspaceViewModel source, IReadOnlyList<InspectorTarget> path)
    {
        Explorer.CopyFrom(source.Explorer);
        Inspector.CopyFrom(source.Inspector, path);
        _ = Explorer.Navigator.ShowAsync(Inspector.ObjectPath);
    }

    private void OnExplorerPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ExplorerViewModel.IsWaiting):
                OnPropertyChanged(nameof(IsWaiting));
                break;
            case nameof(ExplorerViewModel.HasDocument):
                OnPropertyChanged(nameof(VisibleInspector));
                break;
        }
    }

    private void OnObjectPathPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(OpenObjectPath.ObjectIds):
                OpenSelectedObjects();
                break;
            case nameof(OpenObjectPath.SelectedObjects) when !IsReadingList && MissingCount != UnreadableCount:
                _isRefreshingList = true;
                Inspector.Refresh();
                _isRefreshingList = false;
                break;
        }
    }

    private void OpenSelectedObjects()
    {
        if (Explorer.ObjectPath.ObjectIds.SequenceEqual(Inspector.ObjectIds))
        {
            return;
        }

        if (Explorer.ObjectPath.Branch is { } branch)
        {
            Inspector.Open(branch.ObjectIds, branch.Name, branch.Groups);
        }
        else
        {
            Inspector.Open(Explorer.ObjectPath.ObjectIds);
        }
    }

    private void OnRowSelectionPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(OpenRowSelection.IsFindingRows))
        {
            Inspector.IsFindingRows = Explorer.RowSelection.IsFindingRows;
        }
    }

    private void OnRowSelectionOwnerFound(object? sender, OwnerFoundEventArgs eventArgs)
    {
        Inspector.ShowOwner(eventArgs.Owner);
    }

    private void OnNavigatorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is not nameof(ObjectNavigator.IsFindingObjects))
        {
            return;
        }

        if (Explorer.Navigator.IsFindingObjects)
        {
            Inspector.Pause();
        }
        else
        {
            Inspector.Resume();
        }
    }

    private void OnNavigatorPathOpened(object? sender, PathOpenedEventArgs eventArgs)
    {
        Inspector.Open(eventArgs.Path);
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(InspectorViewModel.IsWaiting):
                OnPropertyChanged(nameof(IsWaiting));
                break;
            case nameof(InspectorViewModel.Path) or nameof(InspectorViewModel.RequestedPath):
                Explorer.RowSelection.IsReplacingObjects = Inspector.IsReplacing;
                break;
        }
    }

    private void OnInspectorRefreshed(object? sender, EventArgs eventArgs)
    {
        if (MissingCount > 0 && !_isRefreshingList)
        {
            Explorer.Navigator.ReloadObjects();
        }
    }

    private void OnInspectorNavigated(object? sender, EventArgs eventArgs)
    {
        _ = Explorer.Navigator.ShowAsync(Inspector.ObjectPath);
    }

    private void OnInspectorSelectionSending(object? sender, SelectionSendingEventArgs eventArgs)
    {
        Explorer.SelectionTracker.SkipNextSelection(eventArgs.Objects);
    }

    private void OnInspectorDeletionStarted(object? sender, DeletionStartedEventArgs eventArgs)
    {
        _ = ShowDeletionAsync(eventArgs.Deletion);
    }

    /// <summary>
    ///     Shows the next objects or the remaining ones after a deletion from the list.
    /// </summary>
    private async Task ShowDeletionAsync(Task deletion)
    {
        var hasNextRow = await Explorer.ChangeTracker.SelectNextRowAsync(deletion);

        if (deletion.IsCompletedSuccessfully && !hasNextRow && (!Explorer.ObjectPath.IsObserved || Inspector.CurrentStep?.Target.ObjectIds.SequenceEqual(Explorer.ObjectPath.ObjectIds) is not true))
        {
            Inspector.Refresh();
        }
    }

    private void OnInspectorBranchOpened(object? sender, BranchOpenedEventArgs eventArgs)
    {
        _ = Explorer.Navigator.OpenGroupAsync(eventArgs.Group);
    }

    private void OnInspectorNewWindowRequested(object? sender, InspectorTargetsEventArgs eventArgs)
    {
        _windowService.OpenWindow(this, workspace => workspace.CopyFrom(this, eventArgs.Targets));
    }
}
