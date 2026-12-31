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
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Represents the title of a window in the taskbar.
/// </summary>
/// <example><c>Tower.rvt - RevitLookup</c>, or <c>Wall 850211 - Tower.rvt - RevitLookup</c> for a pinned window.</example>
internal sealed partial class WindowTitle : ObservableObject, IDisposable
{
    private readonly WindowDocument _document;
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private InspectorStep? _step;

    /// <summary>
    ///     Initializes a new instance of the <see cref="WindowTitle" /> class.
    /// </summary>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the version and the documents of Revit.</param>
    public WindowTitle(WindowDocument document, RevitSession session)
    {
        _document = document;
        _session = session;
        Text = CreateText();

        document.PropertyChanged += OnDocumentPropertyChanged;
        session.StateChanged += OnSessionStateChanged;
    }

    /// <summary>
    ///     Gets the title.
    /// </summary>
    [ObservableProperty]
    public partial string Text { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the title starts with the name of the open object.
    /// </summary>
    [ObservableProperty]
    public partial bool HasObjectName { get; set; }

    /// <summary>
    ///     Gets or sets the open objects of the visible section, or <see langword="null" /> if the section shows no members.
    /// </summary>
    [ObservableProperty]
    public partial InspectorViewModel? Inspector { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _document.PropertyChanged -= OnDocumentPropertyChanged;
        _session.StateChanged -= OnSessionStateChanged;
        Inspector = null;
    }

    private string CreateText()
    {
        var text = $"{_document.Name ?? $"Revit {_session.RevitVersion}"} - RevitLookup";

        return HasObjectName && _step is { Target.Name: { Length: > 0 } objectName } ? $"{objectName} - {text}" : text;
    }

    private void Update()
    {
        Text = CreateText();
    }

    private void ObserveStep()
    {
        _step?.PropertyChanged -= OnStepPropertyChanged;
        _step = Inspector?.CurrentStep;
        _step?.PropertyChanged += OnStepPropertyChanged;
        Update();
    }

    partial void OnHasObjectNameChanged(bool value)
    {
        Update();
    }

    partial void OnInspectorChanged(InspectorViewModel? oldValue, InspectorViewModel? newValue)
    {
        oldValue?.PropertyChanged -= OnInspectorPropertyChanged;
        newValue?.PropertyChanged += OnInspectorPropertyChanged;
        ObserveStep();
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(InspectorViewModel.CurrentStep))
        {
            ObserveStep();
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(InspectorStep.Target))
        {
            Update();
        }
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        Update();
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => Update(), null);
    }
}
