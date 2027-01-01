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

namespace RevitLookup.Desktop.Objects.Menus;

/// <summary>
///     Runs the commands of the keys on the objects in the selected rows.
/// </summary>
internal static class SelectionShortcuts
{
    /// <summary>
    ///     Attempts to run the command of a key.
    /// </summary>
    /// <param name="control">The control that received the key.</param>
    /// <param name="commands">The commands on the selected objects.</param>
    /// <param name="eventArgs">The pressed key.</param>
    /// <returns><see langword="true" /> if the key has a command; otherwise, <see langword="false" />.</returns>
    public static bool TryExecute(Control control, ISelectionCommands commands, KeyEventArgs eventArgs)
    {
        if (MenuCommand.SelectInRevit.Gesture.Matches(eventArgs))
        {
            commands.SelectInRevitCommand.Execute(null);
        }
        else if (MenuCommand.ZoomToSelection.Gesture.Matches(eventArgs))
        {
            commands.ShowInRevitCommand.Execute(null);
        }
        else if (MenuCommand.Delete.Gesture.Matches(eventArgs))
        {
            commands.DeleteCommand.Execute(null);
        }
        else if (CommandMenu.CopyGesture.Matches(eventArgs))
        {
            control.Copy(commands, format: null);
        }
        else
        {
            return false;
        }

        return true;
    }
}
