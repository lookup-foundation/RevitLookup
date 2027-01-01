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
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections.Reference.Elements;
using RevitLookup.Desktop.Sections.Reference.Identifiers;
using RevitLookup.Desktop.Sections.Reference.Tree;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Sections.Reference;

/// <summary>
///     Represents the section with the identifiers of the Revit API and the members of their objects.
/// </summary>
internal sealed partial class ReferenceViewModel : SectionViewModel, IDisposable
{
    private readonly IdentifierCatalog _catalog;
    private readonly WindowDocument _document;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly RevitSession _session;
    private readonly IWindowService _windowService;
    private InspectorStep? _step;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ReferenceViewModel" /> class.
    /// </summary>
    /// <param name="catalog">The identifiers, which all windows share.</param>
    /// <param name="inspector">The object of the open identifier.</param>
    /// <param name="elements">The elements with the parameter or of the category.</param>
    /// <param name="objectReader">The requests that open the objects.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the version of Revit.</param>
    /// <param name="waitTimer">The time during which a dialog or a command blocks Revit.</param>
    /// <param name="windowService">The service that opens a new window.</param>
    public ReferenceViewModel(IdentifierCatalog catalog, InspectorViewModel inspector, ElementsViewModel elements, ObjectReader objectReader, OpenObjects openObjects, WindowDocument document, RevitSession session, RevitWaitTimer waitTimer, IWindowService windowService) : base(Section.Reference)
    {
        _catalog = catalog;
        _objectReader = objectReader;
        _openObjects = openObjects;
        _document = document;
        _session = session;
        _windowService = windowService;
        Tree = new IdentifierTreeViewModel(session);
        Inspector = inspector;
        Elements = elements;
        WaitTimer = waitTimer;

        catalog.CatalogChanged += OnCatalogChanged;
        catalog.IsWaitingChanged += OnIsWaitingChanged;
        objectReader.IsWaitingChanged += OnIsWaitingChanged;
        elements.IsWaitingChanged += OnIsWaitingChanged;
        elements.PropertyChanged += OnElementsPropertyChanged;
        elements.DocumentsChanged += OnElementsDocumentsChanged;
        inspector.PropertyChanged += OnInspectorPropertyChanged;
        inspector.NewWindowRequested += OnInspectorNewWindowRequested;
        inspector.Details.PropertyChanged += OnDetailsPropertyChanged;
        Tree.PropertyChanged += OnTreePropertyChanged;
        Tree.NodeSelected += OnTreeNodeSelected;
    }

    /// <summary>
    ///     An event that is raised when Revit returned the labels of a class.
    /// </summary>
    /// <remarks>The rows are the same objects, and the order by their labels can differ.</remarks>
    public event EventHandler? LabelsRead;

    /// <summary>
    ///     Gets the tree of the classes.
    /// </summary>
    public IdentifierTreeViewModel Tree { get; }

    /// <summary>
    ///     Gets the object of the open identifier.
    /// </summary>
    public InspectorViewModel Inspector { get; }

    /// <summary>
    ///     Gets the elements with the parameter or of the category.
    /// </summary>
    public ElementsViewModel Elements { get; }

    /// <summary>
    ///     Gets the time during which a dialog or a command blocks Revit.
    /// </summary>
    public RevitWaitTimer WaitTimer { get; }

    /// <summary>
    ///     Gets the identifiers in the table.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(IsEmpty))]
    public partial IReadOnlyList<IdentifierRow> Rows { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the selected identifier of the table.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DescribedIdentifier), nameof(Values))]
    public partial IdentifierRow? SelectedRow { get; set; }

    /// <summary>
    ///     Gets or sets the text that filters the table.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets the identifier whose object replaces the table, or <see langword="null" /> while the table is visible.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInspecting), nameof(HasMembers), nameof(VisibleInspector), nameof(UsingElements), nameof(DescribedIdentifier), nameof(Values))]
    public partial IdentifierRow? OpenIdentifier { get; private set; }

    /// <summary>
    ///     Gets the reason why the window can't show the object of <see cref="OpenIdentifier" />, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMembers), nameof(VisibleInspector))]
    public partial IdentifierFailure? Failure { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the members replace the table.
    /// </summary>
    public bool IsInspecting => OpenIdentifier is not null;

    /// <summary>
    ///     Gets a value indicating whether Revit returned the object of the open identifier.
    /// </summary>
    public bool HasMembers => IsInspecting && Failure is null;

    /// <inheritdoc />
    public override bool HasInspector => true;

    /// <inheritdoc />
    public override InspectorViewModel? VisibleInspector => HasMembers ? Inspector : null;

    /// <summary>
    ///     Gets a value indicating whether the table contains identifiers of several classes.
    /// </summary>
    public bool HasMultipleClasses => Tree.Branch is { CanHaveMultipleClasses: true };

    /// <summary>
    ///     Gets a value indicating whether each value in the table is a number.
    /// </summary>
    public bool HasOnlyNumbers => Tree.Branch is { CanHaveMultipleClasses: false } branch && branch.Identifiers[0] is { IsParameter: true } or { IsCategory: true };

    /// <summary>
    ///     Gets the number of the identifiers in the table.
    /// </summary>
    public string CountText => _catalog.Classes.Count == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{Rows.Count:N0} {(Rows.Count == 1 ? "identifier" : "identifiers")}");

    /// <summary>
    ///     Gets a value indicating whether the search hides every identifier.
    /// </summary>
    public bool IsEmpty => _catalog.Classes.Count > 0 && Rows.Count == 0;

    /// <summary>
    ///     Gets the open identifier, or the selected one while the table is visible.
    /// </summary>
    public IdentifierRow? DescribedIdentifier => OpenIdentifier ?? SelectedRow;

    /// <summary>
    ///     Gets the description of <see cref="DescribedIdentifier" />.
    /// </summary>
    public IReadOnlyList<NamedValue> Values => DescribedIdentifier is not { } row
        ? []
        :
        [
            new NamedValue { Name = "Label", Text = row.IsRead ? row.Label ?? "No label" : null },
            new NamedValue { Name = row.IsParameter || row.IsCategory ? "Value" : "TypeId", Text = row.IsValuePending ? null : row.Value ?? "No value" },
            new NamedValue { Name = "Code", Text = row.Code }
        ];

    /// <summary>
    ///     Gets the elements of the open identifier while the pane describes its object, or <see langword="null" /> if there is nothing to show.
    /// </summary>
    public ElementsViewModel? UsingElements => IsInspecting && Elements.IsVisible && Inspector.Details.Content?.ObjectId is { } objectId && Inspector.Path is [var step, ..] && step.Target.ObjectIds.Contains(objectId) ? Elements : null;

    /// <summary>
    ///     Gets the message of the failed reading of the identifiers, or <see langword="null" />.
    /// </summary>
    public string? ErrorMessage => _catalog.ErrorMessage;

    /// <summary>
    ///     Gets a value indicating whether a request of the section waits for Revit.
    /// </summary>
    public bool IsWaiting => _catalog.IsWaiting || _objectReader.IsWaiting || Elements.IsWaiting || Inspector.IsWaiting;

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        var section = (ReferenceViewModel)source;
        CopyFrom(section, [..section.Inspector.Path.Select(step => step.Target)]);
    }

    /// <inheritdoc />
    /// <remarks>The reading of the identifiers continues with the ones that failed.</remarks>
    public override void Refresh(SectionPart part)
    {
        if (part is SectionPart.LeftPane || !IsInspecting)
        {
            LoadCommand.Execute(null);
            Elements.Refresh();
        }
        else if (Failure is not null)
        {
            OpenMembersCommand.Execute(OpenIdentifier);
        }
        else
        {
            Inspector.Refresh();
        }
    }

    /// <inheritdoc />
    public override bool TryCancel(SectionPart part)
    {
        if (OpenMembersCommand.IsRunning)
        {
            OpenMembersCommand.Cancel();
            Tree.Identifier = OpenIdentifier;
            StartCounting();

            return true;
        }

        if (Elements.ShowCommand.IsRunning)
        {
            Elements.ShowCommand.Cancel();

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
    /// <remarks>An identifier has the page of its class.</remarks>
    public override Uri? FindDocumentation(SectionPart part)
    {
        return part switch
        {
            SectionPart.LeftPane => Tree.FindDocumentation(),
            SectionPart.Content when HasMembers => Inspector.FindDocumentation(),
            SectionPart.Content when DescribedIdentifier is { } identifier => DocumentationPage.Find(identifier.FullClassName, _session.RevitVersion),
            _ => null
        };
    }

    /// <inheritdoc />
    /// <remarks>The step before the object of an identifier is the table.</remarks>
    public override void GoBack(SectionPart part)
    {
        if (part is not SectionPart.Content || !IsInspecting)
        {
            return;
        }

        if (Inspector.GoBackCommand.CanExecute(null))
        {
            Inspector.GoBackCommand.Execute(null);
        }
        else
        {
            ShowTable();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _catalog.CatalogChanged -= OnCatalogChanged;
        _catalog.IsWaitingChanged -= OnIsWaitingChanged;
        OpenMembersCommand.Cancel();
        _step?.PropertyChanged -= OnStepPropertyChanged;
        Tree.Dispose();
    }

    /// <summary>
    ///     Reads the names and the labels of the identifiers.
    /// </summary>
    [RelayCommand]
    private Task LoadAsync()
    {
        Tree.Show(_catalog.Classes);

        return _catalog.LoadAsync();
    }

    /// <summary>
    ///     Opens the object of an identifier. The previous content is visible until Revit returns the object.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OpenMembersAsync(IdentifierRow identifier, CancellationToken cancellationToken)
    {
        Tree.Identifier = identifier;
        Elements.StopCounting();

        IdentifierFailure? failure = null;
        IReadOnlyList<string> objectIds = [];

        try
        {
            objectIds = [(await _objectReader.OpenAsync(identifier.Code, _document.Id, cancellationToken)).ObjectId];
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception) when (exception.IsConnectionClosed)
        {
            return;
        }
        catch (RemoteRpcException exception)
        {
            failure = IdentifierFailure.Create(identifier, exception);
        }

        OpenIdentifier = identifier;
        Failure = failure;
        Elements.Show(identifier);
        Inspector.Open(objectIds);
        _openObjects.Release(objectIds);
    }

    [RelayCommand]
    private void OpenNewWindow()
    {
        _windowService.OpenWindow(this, section => section.CopyFrom(this));
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
    }

    private void ShowTable()
    {
        OpenMembersCommand.Cancel();
        Tree.Identifier = null;

        if (IsInspecting)
        {
            OpenIdentifier = null;
            Failure = null;
            Inspector.Open([]);
            ShowElements();
        }
    }

    private void CopyFrom(ReferenceViewModel source, IReadOnlyList<InspectorTarget> path)
    {
        Tree.CopyFrom(source.Tree);
        SearchText = source.SearchText;
        SelectedRow = source.SelectedRow;
        OpenIdentifier = source.OpenIdentifier;
        Failure = source.Failure;
        Tree.Identifier = OpenIdentifier;
        Elements.Show(OpenIdentifier ?? SelectedRow);
        Inspector.CopyFrom(source.Inspector, path);
    }

    private void UpdateRows()
    {
        var search = new IdentifierSearch(SearchText);
        var selectedRow = SelectedRow;

        Rows = Tree.Branch is not { } branch ? [] : search.IsEmpty ? branch.Identifiers : [..branch.Identifiers.Where(search.Matches)];
        SelectedRow = selectedRow is not null && Rows.Contains(selectedRow) ? selectedRow : Rows.FirstOrDefault();
    }

    private void ShowElements()
    {
        if (!IsInspecting && Elements.Identifier != SelectedRow)
        {
            Elements.Show(SelectedRow);
        }

        StartCounting();
    }

    private void StartCounting()
    {
        if (Inspector.Details.IsVisible && Failure is null && !Inspector.CanCancel)
        {
            Elements.StartCounting();
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        UpdateRows();
    }

    partial void OnSelectedRowChanged(IdentifierRow? value)
    {
        ShowElements();
    }

    private void OnCatalogChanged(object? sender, EventArgs eventArgs)
    {
        Tree.Show(_catalog.Classes);

        if (SearchText.Length > 0)
        {
            UpdateRows();
        }

        LabelsRead?.Invoke(this, EventArgs.Empty);
        OnPropertyChanged(nameof(Values));
        OnPropertyChanged(nameof(ErrorMessage));
    }

    private void OnIsWaitingChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void OnTreePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(IdentifierTreeViewModel.Branch))
        {
            OnPropertyChanged(nameof(HasMultipleClasses));
            UpdateRows();
        }
    }

    private void OnTreeNodeSelected(object? sender, NodeSelectedEventArgs eventArgs)
    {
        if (eventArgs.Node.Identifier is { } identifier)
        {
            OpenMembersCommand.Execute(identifier);
        }
        else
        {
            ShowTable();
        }
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(InspectorViewModel.IsWaiting):
                OnPropertyChanged(nameof(IsWaiting));
                break;
            case nameof(InspectorViewModel.CurrentStep):
                _step?.PropertyChanged -= OnStepPropertyChanged;
                _step = Inspector.CurrentStep;
                _step?.PropertyChanged += OnStepPropertyChanged;
                StartCounting();
                break;
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(InspectorStep.Status))
        {
            StartCounting();
        }
    }

    private void OnDetailsPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(DetailsViewModel.Content):
                OnPropertyChanged(nameof(UsingElements));
                break;
            case nameof(DetailsViewModel.IsVisible):
                StartCounting();
                break;
        }
    }

    private void OnElementsPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ElementsViewModel.IsVisible))
        {
            OnPropertyChanged(nameof(UsingElements));
        }
    }

    private void OnElementsDocumentsChanged(object? sender, EventArgs eventArgs)
    {
        StartCounting();
    }

    private void OnInspectorNewWindowRequested(object? sender, InspectorTargetsEventArgs eventArgs)
    {
        _windowService.OpenWindow(this, section => section.CopyFrom(this, eventArgs.Targets));
    }
}
