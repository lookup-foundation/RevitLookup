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
using RevitLookup.Desktop.Inspector.Comparison.Table.Columns;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents the choices of a person for the sets of objects in one section of a window.
/// </summary>
internal sealed partial class ComparisonState : ObservableObject
{
    private readonly SettingsFile<ComparisonSettings> _settings;
    private bool _hasCommonValuesInList = true;
    private bool _hasCommonValuesInTable;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparisonState" /> class.
    /// </summary>
    /// <param name="settings">The settings with the layout for the next windows.</param>
    public ComparisonState(SettingsFile<ComparisonSettings> settings)
    {
        _settings = settings;
        Layout = settings.Current.Layout is ComparisonLayout.UnknownFutureValue ? ComparisonLayout.List : settings.Current.Layout;
    }

    /// <summary>
    ///     Gets or sets the layout of the sets.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LayoutIndex), nameof(HasCommonValues), nameof(ValuesIndex), nameof(CanHideCommonValues), nameof(IsChanged))]
    public partial ComparisonLayout Layout { get; set; }

    /// <summary>
    ///     Gets or sets the position of the layout in the list of the layouts.
    /// </summary>
    public int LayoutIndex
    {
        get => (int)Layout;
        set => Layout = (ComparisonLayout)value;
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the layout contains the members that show the same value for all objects.
    /// </summary>
    /// <value>Defaults to <see langword="true" /> for the list and to <see langword="false" /> for the table.</value>
    public bool HasCommonValues
    {
        get => Layout switch
        {
            ComparisonLayout.List => _hasCommonValuesInList,
            ComparisonLayout.Table => _hasCommonValuesInTable,
            _ => false
        };
        set
        {
            if (value == HasCommonValues || !CanHideCommonValues)
            {
                return;
            }

            if (Layout is ComparisonLayout.List)
            {
                _hasCommonValuesInList = value;
            }
            else
            {
                _hasCommonValuesInTable = value;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(ValuesIndex));
            OnPropertyChanged(nameof(IsChanged));
        }
    }

    /// <summary>
    ///     Gets or sets the position of the choice between all members and the members with different values.
    /// </summary>
    public int ValuesIndex
    {
        get => HasCommonValues ? 0 : 1;
        set => HasCommonValues = value == 0;
    }

    /// <summary>
    ///     Gets a value indicating whether <see cref="HasCommonValues" /> changes the layout.
    /// </summary>
    /// <remarks>A chart of one value shows nothing.</remarks>
    public bool CanHideCommonValues => Layout is not ComparisonLayout.Charts;

    /// <summary>
    ///     Gets the columns that a person showed, hid, and moved.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial ColumnSelection Columns { get; private set; } = ColumnSelection.Default;

    /// <summary>
    ///     Gets or sets the text that the names in the list of the columns contain.
    /// </summary>
    public string ColumnSearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets a value indicating whether the filter of the layout differs from the default one.
    /// </summary>
    public bool IsChanged => HasCommonValues != Layout is ComparisonLayout.List || Layout is ComparisonLayout.Table && Columns != ColumnSelection.Default;

    /// <summary>
    ///     Copies the choices of another window.
    /// </summary>
    /// <param name="source">The choices of the other window.</param>
    public void CopyFrom(ComparisonState source)
    {
        _hasCommonValuesInList = source._hasCommonValuesInList;
        _hasCommonValuesInTable = source._hasCommonValuesInTable;
        Columns = source.Columns;
        Layout = source.Layout;
    }

    /// <summary>
    ///     Selects the default filter of the layout.
    /// </summary>
    public void Reset()
    {
        HasCommonValues = Layout is ComparisonLayout.List;

        if (Layout is ComparisonLayout.Table)
        {
            Columns = ColumnSelection.Default;
        }
    }

    /// <summary>
    ///     Shows or hides a column of the table.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isVisible"><see langword="true" /> to show the column; <see langword="false" /> to hide it.</param>
    public void ChooseColumn(MemberKey member, bool isVisible)
    {
        Columns = Columns.Choose(member, isVisible);
    }

    /// <summary>
    ///     Shows each hidden column again.
    /// </summary>
    public void ShowAllColumns()
    {
        Columns = Columns.ShowAll();
    }

    /// <summary>
    ///     Moves a column of the table.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="previousMember">The member on the left side, or <see langword="null" /> for the first position.</param>
    public void MoveColumn(MemberKey member, MemberKey? previousMember)
    {
        Columns = Columns.Move(member, previousMember);
    }

    partial void OnLayoutChanged(ComparisonLayout value)
    {
        _settings.Update(settings => settings with { Layout = value });
    }
}
