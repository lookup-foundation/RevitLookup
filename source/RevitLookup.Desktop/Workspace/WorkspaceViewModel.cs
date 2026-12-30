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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Workspace;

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
    /// <param name="bottomPanel">The panel at the bottom of the window.</param>
    /// <param name="windowService">The service that opens a value in a new window.</param>
    protected WorkspaceViewModel(Section section, ExplorerViewModel explorer, InspectorViewModel inspector, BottomPanelViewModel bottomPanel, IWindowService windowService) : base(section)
    {
        _windowService = windowService;
        Explorer = explorer;
        Inspector = inspector;
        BottomPanel = bottomPanel;
        BottomContent = CreateBottomContent();

        explorer.PropertyChanged += OnExplorerPropertyChanged;
        explorer.OwnerFound += OnExplorerOwnerFound;
        explorer.PathOpened += OnExplorerPathOpened;
        inspector.PropertyChanged += OnInspectorPropertyChanged;
        inspector.Navigated += OnInspectorNavigated;
        inspector.DeletionStarted += OnInspectorDeletionStarted;
        inspector.SelectionSending += OnInspectorSelectionSending;
        inspector.Refreshed += OnInspectorRefreshed;
        inspector.NewWindowRequested += OnInspectorNewWindowRequested;
        inspector.BranchOpened += OnInspectorBranchOpened;
        bottomPanel.PropertyChanged += OnBottomPanelPropertyChanged;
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
    ///     Gets the panel at the bottom of the window.
    /// </summary>
    public BottomPanelViewModel BottomPanel { get; }

    /// <summary>
    ///     Gets the view model of the content in the panel at the bottom, or <see langword="null" /> if the panel is closed.
    /// </summary>
    [ObservableProperty]
    public partial ObservableObject? BottomContent { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a request of the section waits for Revit.
    /// </summary>
    /// <remarks>During a pick, the requests of the list wait for the person, and the tree shows the pick.</remarks>
    public bool IsWaiting => Explorer.IsWaiting || (Inspector.IsWaiting && Explorer.ActivePick is null);

    private bool IsReadingList => Inspector.CurrentStep is { IsLoading: true } or ComparisonStep { IsReading: true };

    /// <summary>
    ///     Gets the number of the open objects that Revit didn't return to the tree.
    /// </summary>
    private int MissingCount => Explorer.Branch is null ? Explorer.ObjectIds.Count - Explorer.SelectedObjects.Count : 0;

    /// <summary>
    ///     Gets the number of the open objects that the list shows without their values.
    /// </summary>
    private int UnreadableCount => Inspector.CurrentStep switch
    {
        { Failure: { } failure } => failure == InspectorFailure.Canceled ? 0 : Explorer.ObjectIds.Count,
        ComparisonStep set => set.UnreadableCount,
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

        if (part is SectionPart.BottomPane && BottomPanel.TryCancel())
        {
            return true;
        }

        if (Explorer.ActivePick is not null && (part is SectionPart.LeftPane || !Inspector.CanCancel))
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

    private ObservableObject? CreateBottomContent()
    {
        return BottomPanel.OpenTab switch
        {
            BottomPanelTab.Events => BottomPanel.Events,
            BottomPanelTab.Profiler => new ProfilerViewModel(Inspector),
            _ => null
        };
    }

    private void CopyFrom(WorkspaceViewModel source, IReadOnlyList<InspectorTarget> path)
    {
        Explorer.CopyFrom(source.Explorer);
        Inspector.CopyFrom(source.Inspector, path);
        Explorer.ShowCommand.Execute(Inspector.ObjectPath);
    }

    private void OnExplorerPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ExplorerViewModel.ObjectIds):
                OpenSelectedObjects();
                break;
            case nameof(ExplorerViewModel.SelectedObjects) when !IsReadingList && MissingCount != UnreadableCount:
                // The list shows why Revit didn't return an object, or its values after the undo of a deletion
                _isRefreshingList = true;
                Inspector.Refresh();
                _isRefreshingList = false;
                break;
            case nameof(ExplorerViewModel.IsFindingObjects) when Explorer.IsFindingObjects:
                Inspector.Pause();
                break;
            case nameof(ExplorerViewModel.IsFindingObjects):
                Inspector.Resume();
                break;
            case nameof(ExplorerViewModel.IsFindingRows):
                Inspector.IsFindingRows = Explorer.IsFindingRows;
                break;
            case nameof(ExplorerViewModel.IsWaiting):
                OnPropertyChanged(nameof(IsWaiting));
                break;
        }
    }

    // A refresh of the tree and an object that the list opened don't replace the path
    private void OpenSelectedObjects()
    {
        if (Explorer.ObjectIds.SequenceEqual(Inspector.ObjectIds))
        {
            return;
        }

        if (Explorer.Branch is { } branch)
        {
            Inspector.Open(branch.ObjectIds, branch.Name, branch.Groups);
        }
        else
        {
            Inspector.Open(Explorer.ObjectIds);
        }
    }

    private void OnExplorerOwnerFound(object? sender, InspectedObject owner)
    {
        Inspector.ShowOwner(owner);
    }

    private void OnExplorerPathOpened(object? sender, OpenedPath path)
    {
        Inspector.Open(path);
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(InspectorViewModel.IsWaiting):
                OnPropertyChanged(nameof(IsWaiting));
                break;
            case nameof(InspectorViewModel.Path) or nameof(InspectorViewModel.RequestedPath):
                Explorer.IsReplacingObjects = Inspector.IsReplacing;
                break;
        }
    }

    // Only the open profiler sorts the members after each change of their list
    private void OnBottomPanelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(BottomPanelViewModel.OpenTab))
        {
            (BottomContent as ProfilerViewModel)?.Dispose();
            BottomContent = CreateBottomContent();
        }
    }

    // After a successful reading, the commands of the tree require the objects that Revit didn't return before
    private void OnInspectorRefreshed(object? sender, EventArgs eventArgs)
    {
        if (MissingCount > 0 && !_isRefreshingList)
        {
            Explorer.ReloadObjects();
        }
    }

    private void OnInspectorNavigated(object? sender, EventArgs eventArgs)
    {
        Explorer.ShowCommand.Execute(Inspector.ObjectPath);
    }

    private void OnInspectorSelectionSending(object? sender, IReadOnlyList<InspectedObject> objects)
    {
        Explorer.IgnoreSelection(objects);
    }

    private void OnInspectorDeletionStarted(object? sender, Task deletion)
    {
        _ = ShowDeletionAsync(deletion);
    }

    /// <summary>
    ///     Shows the next objects or the remaining ones after a deletion from the list.
    /// </summary>
    private async Task ShowDeletionAsync(Task deletion)
    {
        var hasNextRow = await Explorer.SelectNextRowAsync(deletion);

        // The tree finds only a deletion of its selected objects. The items of a collection and a large set require a refresh
        if (deletion.IsCompletedSuccessfully && !hasNextRow && (!Explorer.IsObservingObjects || Inspector.CurrentStep?.Target.ObjectIds.SequenceEqual(Explorer.ObjectIds) is not true))
        {
            Inspector.Refresh();
        }
    }

    private void OnInspectorBranchOpened(object? sender, ObjectGroup group)
    {
        Explorer.OpenGroupCommand.Execute(group);
    }

    private void OnInspectorNewWindowRequested(object? sender, IReadOnlyList<InspectorTarget> path)
    {
        _windowService.OpenNewWindow(this, workspace => workspace.CopyFrom(this, path));
    }
}
