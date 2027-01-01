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
using RevitLookup.Contracts.Selection;
using RevitLookup.Playground.Revit.Desktop;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the pick that RevitLookup waits for.
/// </summary>
internal sealed partial class PickViewModel : ObservableObject, IDisposable
{
    private readonly DesktopSession _session;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PickViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public PickViewModel(DesktopSession session)
    {
        _session = session;

        Refresh();
        session.Restarted += OnSessionChanged;
        session.PickChanged += OnSessionChanged;
    }

    /// <summary>
    ///     Gets the kind of the object that RevitLookup asks a person to pick, or <see langword="null" /> if no pick is active.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive), nameof(Title))]
    [NotifyCanExecuteChangedFor(nameof(PickCommand), nameof(CancelCommand))]
    public partial PickKind? Kind { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether RevitLookup asks a person to pick an object.
    /// </summary>
    public bool IsActive => Kind is not null;

    /// <summary>
    ///     Gets the text about the object that RevitLookup asks a person to pick.
    /// </summary>
    public string Title => Kind switch
    {
        PickKind.Face => "Pick a face",
        PickKind.Edge => "Pick an edge",
        PickKind.Point => "Pick a point",
        PickKind.SubElement => "Pick a subelement",
        PickKind.LinkedElement => "Pick a linked element",
        _ => string.Empty
    };

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionChanged;
        _session.PickChanged -= OnSessionChanged;
    }

    [RelayCommand(CanExecute = nameof(IsActive))]
    private void Pick()
    {
        _session.Addin.Selection.CompletePick(isCanceled: false);
    }

    [RelayCommand(CanExecute = nameof(IsActive))]
    private void Cancel()
    {
        _session.Addin.Selection.CompletePick(isCanceled: true);
    }

    private void OnSessionChanged(object? sender, EventArgs eventArgs)
    {
        Refresh();
    }

    private void Refresh()
    {
        Kind = _session.Addin.Selection.ActivePickKind;
    }
}
