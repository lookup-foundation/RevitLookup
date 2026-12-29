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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Inspector.Editing;

/// <summary>
///     Represents the view of a <see cref="ValueEditor" /> in a row of a list or in a cell of a table.
/// </summary>
/// <remarks>The key Enter and the loss of the focus write the text. The key Esc returns the previous value.</remarks>
internal sealed partial class ValueEditorView : UserControl
{
    /// <summary>
    ///     The class of a row whose height fits the reason under the field.
    /// </summary>
    private const string EditedRowClass = "edited";

    private ValueEditor? _editor;

    /// <summary>
    ///     The row of the list or the table, which receives the focus after the change.
    /// </summary>
    private InputElement? _owner;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ValueEditorView" /> class.
    /// </summary>
    public ValueEditorView()
    {
        InitializeComponent();
        LostFocus += OnLostFocus;
    }

    /// <summary>
    ///     Determines whether an event belongs to a field.
    /// </summary>
    /// <param name="source">The source of the event.</param>
    /// <returns><see langword="true" /> if a person uses the field; <see langword="false" /> if a person uses its row.</returns>
    /// <remarks>The names of a list belong to a popup, which has another visual tree.</remarks>
    public static bool Contains(object? source)
    {
        return (source as Visual)?.FindAncestorOfType<ValueEditorView>(includeSelf: true) is not null || (source as ILogical)?.FindLogicalAncestorOfType<ValueEditorView>() is not null;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnAttachedToVisualTree(eventArgs);

        var row = this.FindAncestorOfType<ListBoxItem>();
        row?.Classes.Add(EditedRowClass);
        _owner = row ?? (InputElement?)this.FindAncestorOfType<DataGrid>();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnDetachedFromVisualTree(eventArgs);

        _owner?.Classes.Remove(EditedRowClass);
        _owner = null;
    }

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs eventArgs)
    {
        base.OnLoaded(eventArgs);

        if (_editor is null or { HasErrors: true })
        {
            return;
        }

        if (_editor.Options is null)
        {
            TextField.Focus();
            TextField.SelectAll();
        }
        else
        {
            OptionField.Focus();
            OptionField.IsDropDownOpen = true;
        }
    }

    /// <inheritdoc />
    /// <remarks>The reason under the last visible field can be outside the list.</remarks>
    protected override void OnSizeChanged(SizeChangedEventArgs eventArgs)
    {
        base.OnSizeChanged(eventArgs);

        if (IsKeyboardFocusWithin)
        {
            this.BringIntoView();
        }
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _editor?.PropertyChanged -= OnEditorPropertyChanged;
        _editor = DataContext as ValueEditor;
        _editor?.PropertyChanged += OnEditorPropertyChanged;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        base.OnKeyDown(eventArgs);

        if (eventArgs.Handled)
        {
            return;
        }

        switch (eventArgs.Key)
        {
            case Key.Enter:
                _ = _editor?.CommitAsync();
                break;
            case Key.Escape:
                _editor?.Cancel();
                break;
            // These keys move the selection of the rows
            case Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End:
                break;
            default:
                return;
        }

        eventArgs.Handled = true;
    }

    // The menu of the text box and the list of the names also take the focus. A field outside the visible part of the list has no visual parent.
    private void OnLostFocus(object? sender, FocusChangedEventArgs eventArgs)
    {
        if (_owner is not null && TextField.ContextFlyout is not { IsOpen: true } && !OptionField.IsDropDownOpen)
        {
            _ = _editor?.CommitAsync();
        }
    }

    private void OnOptionFieldDropDownClosed(object? sender, EventArgs eventArgs)
    {
        _ = _editor?.CommitAsync();
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ValueEditor.IsClosed) && IsKeyboardFocusWithin)
        {
            _owner?.Focus();
        }
    }
}
