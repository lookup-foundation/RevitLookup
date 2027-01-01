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
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections.Reference.Identifiers;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Trees;

namespace RevitLookup.Desktop.Sections.Reference.Tree;

/// <summary>
///     Represents the tree of the classes and its search in all of them.
/// </summary>
internal sealed partial class IdentifierTreeViewModel : ObservableObject, ITreeSearch, IDisposable
{
    private const string AllIdentifiersName = "All identifiers";

    private readonly RevitSession _session;
    private string _branchName = AllIdentifiersName;
    private IReadOnlyList<IdentifierGroup> _classes = [];

    /// <summary>
    ///     The tree without the search, which preserves the expanded classes.
    /// </summary>
    private IdentifierTree _completeTree = new([], isExpanded: false);

    /// <summary>
    ///     Initializes a new instance of the <see cref="IdentifierTreeViewModel" /> class.
    /// </summary>
    /// <param name="session">The session with the version of Revit.</param>
    public IdentifierTreeViewModel(RevitSession session)
    {
        _session = session;
        Tree = _completeTree;
    }

    /// <summary>
    ///     An event that is raised when a person selects a row.
    /// </summary>
    public event EventHandler<NodeSelectedEventArgs>? NodeSelected;

    /// <summary>
    ///     An event that is raised when the control must scroll to a row.
    /// </summary>
    public event EventHandler<BringIntoViewRequestedEventArgs>? BringIntoViewRequested;

    /// <summary>
    ///     Gets the visible rows.
    /// </summary>
    [ObservableProperty]
    public partial IdentifierTree Tree { get; private set; }

    /// <summary>
    ///     Gets the last selected row of the first level, or <see langword="null" /> until Revit returns the classes.
    /// </summary>
    /// <remarks>During a search, the row contains only the found identifiers.</remarks>
    [ObservableProperty]
    public partial IdentifierNode? Branch { get; private set; }

    /// <summary>
    ///     Gets or sets the marked identifier, or <see langword="null" /> to mark <see cref="Branch" />.
    /// </summary>
    [ObservableProperty]
    public partial IdentifierRow? Identifier { get; set; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool IsSearchOpen { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the search found nothing.
    /// </summary>
    [ObservableProperty]
    public partial bool HasNoMatches { get; private set; }

    /// <inheritdoc />
    public string SearchPrompt => "Name, label, or value";

    /// <summary>
    ///     Shows the classes. If the tree has them, the search finds the labels that Revit returned after its start.
    /// </summary>
    /// <param name="classes">The classes.</param>
    public void Show(IReadOnlyList<IdentifierGroup> classes)
    {
        if (!ReferenceEquals(_classes, classes))
        {
            _classes = classes;
            _completeTree.Dispose();
            _completeTree = CreateCompleteTree();
            _completeTree.NodeSelected += OnTreeNodeSelected;
            Update();
        }
        else if (SearchText.Length > 0)
        {
            Update();
        }
    }

    /// <summary>
    ///     Copies the search and the marked row of another window.
    /// </summary>
    /// <param name="source">The tree of the other window.</param>
    public void CopyFrom(IdentifierTreeViewModel source)
    {
        _branchName = source._branchName;
        Identifier = source.Identifier;
        Show(source._classes);
        SearchText = source.SearchText;
        IsSearchOpen = source.IsSearchOpen;
    }

    /// <summary>
    ///     Finds the page of the class in the marked row.
    /// </summary>
    /// <returns>The address, or <see langword="null" /> if the row has identifiers of several classes.</returns>
    public Uri? FindDocumentation()
    {
        return Tree.SelectedNode is { CanHaveMultipleClasses: false } node ? DocumentationPage.Find(node.Identifiers[0].FullClassName, _session.RevitVersion) : null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Tree.Dispose();
        _completeTree.Dispose();
    }

    /// <summary>
    ///     Opens the only identifier that the search found.
    /// </summary>
    [RelayCommand]
    private void OpenMatch()
    {
        if (Tree != _completeTree && Tree.Nodes is [{ Children: [var match] }])
        {
            Tree.Select(match);
            Open(match);
        }
    }

    [RelayCommand]
    private void CloseSearch()
    {
        IsSearchOpen = false;
    }

    partial void OnSearchTextChanged(string value)
    {
        Update();
    }

    partial void OnIsSearchOpenChanged(bool value)
    {
        if (!value)
        {
            SearchText = string.Empty;
        }
    }

    partial void OnIdentifierChanged(IdentifierRow? value)
    {
        // A scroll during a click cancels the menu of the row
        MarkRow(shouldBringIntoView: FindMarkedNode() != Tree.SelectedNode);
    }

    private IdentifierTree CreateCompleteTree()
    {
        return new IdentifierTree(
        [
            new IdentifierNode(AllIdentifiersName, [.._classes.SelectMany(static group => group.Identifiers)], hasChildren: false),
            .._classes.Select(static group => new IdentifierNode(group.Name, group.Identifiers, hasChildren: true))
        ], isExpanded: false);
    }

    private void Update()
    {
        var previousTree = Tree;
        var search = new IdentifierSearch(SearchText);

        if (search.IsEmpty)
        {
            Tree = _completeTree;
        }
        else
        {
            Tree = new IdentifierTree(FindNodes(search), isExpanded: true);
            Tree.NodeSelected += OnTreeNodeSelected;
        }

        HasNoMatches = !search.IsEmpty && Tree.Nodes.Count == 0;
        Branch = Tree.FindBranch(_branchName) ?? _completeTree.FindBranch(_branchName);

        MarkRow(shouldBringIntoView: search.IsEmpty);

        if (previousTree != _completeTree)
        {
            previousTree.Dispose();
        }
    }

    private IdentifierNode[] FindNodes(IdentifierSearch search)
    {
        return
        [
            .._classes
                .Select(group => new IdentifierNode(group.Name, search.Matches(group) ? group.Identifiers : [..group.Identifiers.Where(search.Matches)], hasChildren: true))
                .Where(static node => node.Identifiers.Count > 0)
        ];
    }

    private IdentifierNode? FindMarkedNode()
    {
        return Identifier is { } identifier ? Tree.Find(identifier) : Tree.FindBranch(_branchName);
    }

    private void MarkRow(bool shouldBringIntoView)
    {
        var node = FindMarkedNode();
        var row = node is not null && shouldBringIntoView ? Tree.ExpandParents(node) : -1;
        Tree.Select(node);

        if (row >= 0)
        {
            BringIntoViewRequested?.Invoke(this, new BringIntoViewRequestedEventArgs(row));
        }
    }

    private void Open(IdentifierNode node)
    {
        if (node.Identifier is null)
        {
            _branchName = node.Name;
            Branch = node;
        }

        Identifier = node.Identifier;
        NodeSelected?.Invoke(this, new NodeSelectedEventArgs(node));
    }

    private void OnTreeNodeSelected(object? sender, NodeSelectedEventArgs eventArgs)
    {
        Open(eventArgs.Node);
    }
}
