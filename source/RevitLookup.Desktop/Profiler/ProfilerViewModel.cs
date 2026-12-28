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

using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Profiler;

/// <summary>
///     Represents the evaluated members of the open object, by default from the slowest to the fastest.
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
    /// <remarks>An update changes the content of the rows, because the table preserves its position and its controls for them.</remarks>
    public ObservableCollection<ProfiledMember> Members { get; } = [];

    /// <summary>
    ///     Gets the column that determines the order of the members.
    /// </summary>
    [ObservableProperty]
    public partial ProfilerColumn SortColumn { get; private set; } = ProfilerColumn.Time;

    /// <summary>
    ///     Gets a value indicating whether the largest value is the first one.
    /// </summary>
    [ObservableProperty]
    public partial bool IsDescending { get; private set; } = true;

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

    /// <summary>
    ///     Sorts the members by a column, or reverses their order if the column already determines it.
    /// </summary>
    /// <param name="column">The column. The first order of the numbers is descending, and the one of the names is ascending.</param>
    public void Sort(ProfilerColumn column)
    {
        IsDescending = column == SortColumn ? !IsDescending : column is not ProfilerColumn.Member;
        SortColumn = column;

        ShowMembers();
    }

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
        var rows = _step is null ? [] : SortRows(_step.EvaluatedMembers).ToArray();
        var slowestTime = rows.Max(row => row.Member.ComputationMilliseconds) ?? 0;
        var totalTime = rows.Sum(row => row.Member.ComputationMilliseconds) ?? 0;

        for (var position = 0; position < rows.Length; position++)
        {
            if (position < Members.Count)
            {
                Members[position].Show(rows[position], slowestTime, totalTime);
            }
            else
            {
                Members.Add(new ProfiledMember(rows[position], slowestTime, totalTime));
            }
        }

        while (Members.Count > rows.Length)
        {
            Members.RemoveAt(Members.Count - 1);
        }

        SelectedMember = Members.FirstOrDefault(member => member.Row == selectedRow);
        OnPropertyChanged(nameof(IsEmpty));
    }

    // Revit on .NET Framework doesn't measure the memory, and a member without a size is always at the end
    private IOrderedEnumerable<MemberRow> SortRows(IEnumerable<MemberRow> rows)
    {
        return SortColumn switch
        {
            ProfilerColumn.Member when IsDescending => rows.OrderByDescending(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ProfilerColumn.Member => rows.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ProfilerColumn.AllocatedSize => rows.OrderBy(row => row.Member.AllocatedBytes is null).ThenBy(row => IsDescending ? -row.Member.AllocatedBytes : row.Member.AllocatedBytes),
            _ => rows.OrderBy(row => IsDescending ? -row.Member.ComputationMilliseconds : row.Member.ComputationMilliseconds)
        };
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
        switch (eventArgs.PropertyName)
        {
            case nameof(MembersStep.EvaluatedMembers):
                ShowMembers();
                break;
            case nameof(MembersStep.IsPending):
                OnPropertyChanged(nameof(IsEmpty));
                break;
        }
    }
}
