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

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Represents the value of one member of one object.
/// </summary>
/// <remarks>The <see cref="DataGrid" /> creates the cells of all columns. A cell outside the visible part of the table has no content.</remarks>
internal sealed class ComparedCell : Decorator
{
    private readonly MemberColumn _column;
    private bool _isOutdated = true;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparedCell" /> class.
    /// </summary>
    /// <param name="column">The column with the member.</param>
    public ComparedCell(MemberColumn column)
    {
        _column = column;
    }

    /// <summary>
    ///     Gets the member.
    /// </summary>
    public ComparedRow Member => _column.Member;

    /// <summary>
    ///     Gets the value, or <see langword="null" /> if Revit hasn't returned it.
    /// </summary>
    public ValueShare? Value => DataContext is ItemRow row ? _column.Step.FindValue(row, Member) : null;

    /// <summary>
    ///     Shows the value again after a change of the values or of the settings.
    /// </summary>
    public void Update()
    {
        _isOutdated = true;
        InvalidateMeasure();
    }

    /// <inheritdoc />
    /// <remarks>The layout calls the method only for a visible cell.</remarks>
    public override void ApplyTemplate()
    {
        base.ApplyTemplate();

        if (!_isOutdated)
        {
            return;
        }

        _isOutdated = false;
        ShowValue();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);
        Update();
    }

    // A reading in the background updates the cells, and the field preserves the text of the person
    private void ShowEditor(ValueEditor editor)
    {
        if (Child is not ValueEditorView view || view.DataContext != editor)
        {
            Child = new ValueEditorView { DataContext = editor };
        }
    }

    private void ShowValue()
    {
        if (DataContext is not ItemRow row)
        {
            Child = null;
            return;
        }

        if (Member.Editor is { } editor && _column.Step.Table.EditedRow == row)
        {
            ShowEditor(editor);
            return;
        }

        var value = Value;
        if (value is null)
        {
            Child = row.IsUnread ? new Skeleton { Width = (double)ContentConverters.PendingWidth.Convert(row.ObjectId, typeof(double), parameter: null, CultureInfo.InvariantCulture)! } : null;
            return;
        }

        if (Child is not ContentPresenter presenter)
        {
            presenter = new ContentPresenter { VerticalContentAlignment = VerticalAlignment.Center };
            Child = presenter;
        }

        var member = Member;
        var step = _column.Step;
        presenter.Content = ValueFormatter.Format(new MemberContent(value.Member, new RelayCommand(() => step.OpenValue(row, member, isNewWindow: false)), step.DecimalDigitCount));
    }
}
