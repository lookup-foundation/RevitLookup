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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Profiler;

/// <summary>
///     Represents the evaluated members of the open object, from the slowest to the fastest.
/// </summary>
/// <remarks>The list of the members evaluates each member. The profiler reads only the results.</remarks>
internal sealed partial class ProfilerViewModel : ObservableObject, IDisposable
{
    private readonly InspectorViewModel _inspector;
    private MembersStep? _step;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ProfilerViewModel" /> class.
    /// </summary>
    /// <param name="inspector">The open objects of the section.</param>
    public ProfilerViewModel(InspectorViewModel inspector)
    {
        _inspector = inspector;
        inspector.PropertyChanged += OnInspectorPropertyChanged;

        ShowStep(inspector.CurrentStep as MembersStep);
    }

    /// <summary>
    ///     Gets the evaluated members.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<ProfiledMember> Members { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the selected member.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FindCommand))]
    public partial ProfiledMember? SelectedMember { get; set; }

    /// <summary>
    ///     Gets a value indicating whether Revit read the open object and evaluated no member.
    /// </summary>
    public bool IsEmpty => Members.Count == 0 && _step is not { CanCancel: true };

    /// <inheritdoc />
    public void Dispose()
    {
        _inspector.PropertyChanged -= OnInspectorPropertyChanged;
        _step?.PropertyChanged -= OnStepPropertyChanged;
    }

    /// <summary>
    ///     Selects the member in the list of the open object.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasSelectedMember))]
    private void Find()
    {
        SelectedMember!.Row.Find();
    }

    private bool HasSelectedMember()
    {
        return SelectedMember is not null;
    }

    private void ShowStep(MembersStep? step)
    {
        _step?.PropertyChanged -= OnStepPropertyChanged;
        _step = step;
        _step?.PropertyChanged += OnStepPropertyChanged;

        ShowMembers();
    }

    private void ShowMembers()
    {
        var selectedRow = SelectedMember?.Row;

        Members = CreateMembers(_step?.EvaluatedMembers ?? []);
        SelectedMember = Members.FirstOrDefault(member => member.Row == selectedRow);
    }

    private static IReadOnlyList<ProfiledMember> CreateMembers(IReadOnlyList<MemberRow> rows)
    {
        var slowestTime = rows.Max(row => row.Member.ComputationMilliseconds) ?? 0;
        var totalTime = rows.Sum(row => row.Member.ComputationMilliseconds) ?? 0;

        return rows.Select(row => (Row: row, Milliseconds: row.Member.ComputationMilliseconds!.Value))
            .OrderByDescending(member => member.Milliseconds)
            .Select(member => new ProfiledMember
            {
                Row = member.Row,
                Milliseconds = member.Milliseconds,
                AllocatedBytes = member.Row.Member.AllocatedBytes,
                SlowestFraction = slowestTime > 0 ? member.Milliseconds / slowestTime : 0,
                TotalFraction = totalTime > 0 ? member.Milliseconds / totalTime : 0
            })
            .ToArray();
    }

    private void OnInspectorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(InspectorViewModel.CurrentStep))
        {
            ShowStep(_inspector.CurrentStep as MembersStep);
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MembersStep.EvaluatedMembers))
        {
            ShowMembers();
        }

        if (eventArgs.PropertyName is nameof(MembersStep.EvaluatedMembers) or nameof(MembersStep.IsPending))
        {
            OnPropertyChanged(nameof(IsEmpty));
        }
    }
}
