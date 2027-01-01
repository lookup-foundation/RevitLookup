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
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Events;

namespace RevitLookup.Playground.Revit.ControlPanel.Documents;

/// <summary>
///     Represents the random events that a person raises in Revit.
/// </summary>
internal sealed partial class RandomEventsViewModel : ObservableObject, IDisposable
{
    private readonly DesktopSession _session;
    private EventGenerator _generator;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RandomEventsViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public RandomEventsViewModel(DesktopSession session)
    {
        _session = session;
        _generator = CreateGenerator();
        session.Restarted += OnSessionRestarted;
    }

    /// <summary>
    ///     Gets the numbers of the events that <see cref="RaiseCommand" /> can raise.
    /// </summary>
    public IReadOnlyList<int> Counts { get; } = [1, 100, 1_000, 10_000];

    /// <summary>
    ///     Gets or sets the number of the events that <see cref="RaiseCommand" /> raises.
    /// </summary>
    [ObservableProperty]
    public partial int Count { get; set; } = 1;

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
    }

    [RelayCommand]
    private void Raise()
    {
        var events = _session.Addin.Events;
        var names = events.SubscribedNames;

        for (var index = 0; index < Count && _generator.Create(names) is { } randomEvent; index++)
        {
            events.Raise(randomEvent);
        }
    }

    private EventGenerator CreateGenerator()
    {
        return new EventGenerator(_session.Addin.Revit, _session.Addin.Events.ArgumentTypes);
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        _generator = CreateGenerator();
    }
}
