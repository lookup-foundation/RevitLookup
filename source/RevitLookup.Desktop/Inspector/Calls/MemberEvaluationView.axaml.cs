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
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Inspector.Calls;

/// <summary>
///     Represents the view of a <see cref="MemberCall" />.
/// </summary>
/// <remarks>The key Enter in a field calls the member. The key Esc returns to its row.</remarks>
internal sealed partial class MemberEvaluationView : UserControl
{
    private MemberCall? _call;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberEvaluationView" /> class.
    /// </summary>
    public MemberEvaluationView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _call?.PropertyChanged -= OnCallPropertyChanged;
        _call = DataContext as MemberCall;
        _call?.PropertyChanged += OnCallPropertyChanged;

        FocusRequestedArgument();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        base.OnKeyDown(eventArgs);

        if (eventArgs.Handled || _call is null || eventArgs.Source is not Visual { DataContext: ArgumentInput })
        {
            return;
        }

        switch (eventArgs.Key)
        {
            case Key.Enter:
                if (_call.IsSupported)
                {
                    _call.EvaluateCommand.Execute(null);
                }

                break;
            case Key.Escape:
                _call.ReturnToRow();
                break;
            default:
                return;
        }

        eventArgs.Handled = true;
    }

    private void OnCallPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MemberCall.RequestedArgument))
        {
            FocusRequestedArgument();
        }
    }

    // The fields of another member appear after the layout
    private void FocusRequestedArgument()
    {
        if (_call is { RequestedArgument: { } argument } call)
        {
            call.CompleteRequest();
            Dispatcher.UIThread.Post(() => Focus(argument), DispatcherPriority.Loaded);
        }
    }

    private void Focus(ArgumentInput argument)
    {
        var field = this.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.DataContext == argument && control is TextBox or ComboBox && control.IsEffectivelyVisible);
        field?.Focus(NavigationMethod.Tab);
    }
}
