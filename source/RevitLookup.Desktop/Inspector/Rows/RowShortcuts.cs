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

using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects.Menus;

namespace RevitLookup.Desktop.Inspector.Rows;

/// <summary>
///     Runs the commands of the keys that act on the selected rows of a step.
/// </summary>
internal static class RowShortcuts
{
    /// <summary>
    ///     Attempts to run the command of a key.
    /// </summary>
    /// <param name="control">The control that received the key.</param>
    /// <param name="inspector">The open object, whose commands act on the selected rows.</param>
    /// <param name="step">The step with the selected rows.</param>
    /// <param name="eventArgs">The pressed key.</param>
    /// <returns><see langword="true" /> if the key has a command for the selected row; otherwise, <see langword="false" />.</returns>
    public static bool TryExecute(Control control, InspectorViewModel inspector, InspectorStep step, KeyEventArgs eventArgs)
    {
        switch (eventArgs.KeyModifiers, eventArgs.Key)
        {
            case (KeyModifiers.None, Key.Enter):
                return step.TryOpenSelectedRow(isNewWindow: false);
            case (KeyModifiers.Shift, Key.Enter):
                return step.TryOpenSelectedRow(isNewWindow: true);
            case (KeyModifiers.None, Key.F2) when step.EditableMember is { } member:
                inspector.EditValueCommand.Execute(member);
                return true;
            default:
                return SelectionShortcuts.TryExecute(control, inspector, eventArgs);
        }
    }
}
