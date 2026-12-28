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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Model;

/// <summary>
///     Represents the section Model.
/// </summary>
internal sealed class ModelViewModel : ExplorerSectionViewModel, IDisposable
{
    private readonly OpenObjects _openObjects;
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly IWindowService _windowService;
    private bool _isRequested;
    private IReadOnlyList<string> _requestedIds = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelViewModel" /> class.
    /// </summary>
    /// <param name="explorer">The tree with the elements of the open documents.</param>
    /// <param name="inspector">The open object.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="session">The session with the selection of Revit.</param>
    /// <param name="windowService">The service that opens a value in a new window.</param>
    public ModelViewModel([FromKeyedServices(Section.Model)] ExplorerViewModel explorer, InspectorViewModel inspector, OpenObjects openObjects, RevitSession session, IWindowService windowService) : base(Section.Model, explorer)
    {
        _openObjects = openObjects;
        _session = session;
        _windowService = windowService;
        Inspector = inspector;

        inspector.NewWindowRequested += OnInspectorNewWindowRequested;
        session.SelectionChanged += OnSessionSelectionChanged;
    }

    /// <summary>
    ///     Gets the open object.
    /// </summary>
    public InspectorViewModel Inspector { get; }

    /// <inheritdoc />
    /// <remarks>If a request has no objects and the section has no content, the section opens the selection of Revit.</remarks>
    public override void Open(WindowRequest request)
    {
        _isRequested = true;

        if (request.ObjectIds.Count == 0)
        {
            OpenSelection();
            return;
        }

        _openObjects.Add(request.ObjectIds);
        Inspector.Open(request.ObjectIds);
        _openObjects.Release(_requestedIds);
        _requestedIds = request.ObjectIds;
    }

    /// <inheritdoc />
    public override void CopyFrom(SectionViewModel source)
    {
        base.CopyFrom(source);

        var inspector = ((ModelViewModel)source).Inspector;
        Inspector.CopyFrom(inspector, inspector.Path.Select(step => step.Target).ToArray());
    }

    /// <inheritdoc />
    public override void Refresh()
    {
        Inspector.Refresh();
    }

    /// <inheritdoc />
    public override void Cancel()
    {
        Inspector.Cancel();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.SelectionChanged -= OnSessionSelectionChanged;
        _openObjects.Release(_requestedIds);
    }

    private void OpenSelection()
    {
        if (_isRequested && Inspector.CurrentStep is null)
        {
            Inspector.Open(_session.SelectedObjectIds);
        }
    }

    private void OnSessionSelectionChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => OpenSelection(), null);
    }

    private void OnInspectorNewWindowRequested(object? sender, IReadOnlyList<InspectorTarget> path)
    {
        _windowService.OpenNewWindow(this, model => model.Inspector.CopyFrom(Inspector, path));
    }
}
