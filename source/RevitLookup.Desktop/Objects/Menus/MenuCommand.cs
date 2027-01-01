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

using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Icons;

namespace RevitLookup.Desktop.Objects.Menus;

/// <summary>
///     Represents a command of the context menus that also has keys.
/// </summary>
/// <param name="Name">The name of the command.</param>
/// <param name="Gesture">The keys of the command.</param>
/// <param name="Icon">The icon that the command also has on a button of the window, or <see langword="null" />.</param>
internal sealed record MenuCommand(string Name, KeyGesture Gesture, Symbol? Icon = null)
{
    /// <summary>
    ///     Gets the command that opens an object or a value in a new window.
    /// </summary>
    public static MenuCommand OpenInNewWindow { get; } = new("Open in New Window", new KeyGesture(Key.Enter, KeyModifiers.Shift), Symbol.WindowNew);

    /// <summary>
    ///     Gets the command that evaluates a member for the first time.
    /// </summary>
    public static MenuCommand Evaluate { get; } = new("Evaluate", new KeyGesture(Key.Enter), Symbol.Play);

    /// <summary>
    ///     Gets the command that evaluates a member with a value or an exception.
    /// </summary>
    public static MenuCommand EvaluateAgain { get; } = new("Evaluate Again", new KeyGesture(Key.F8), Symbol.Play);

    /// <summary>
    ///     Gets the command that evaluates a member in a transaction.
    /// </summary>
    public static MenuCommand EvaluateInTransaction { get; } = new("Evaluate in a Transaction", new KeyGesture(Key.F8, KeyModifiers.Alt));

    /// <summary>
    ///     Gets the command that edits the value of a member.
    /// </summary>
    public static MenuCommand Edit { get; } = new("Edit", new KeyGesture(Key.F2), Symbol.Edit);

    /// <summary>
    ///     Gets the command that reads the open object again.
    /// </summary>
    public static MenuCommand Refresh { get; } = new("Refresh", new KeyGesture(Key.F5), Symbol.ArrowClockwise);

    /// <summary>
    ///     Gets the command that selects elements in Revit.
    /// </summary>
    public static MenuCommand SelectInRevit { get; } = new("Select in Revit", new KeyGesture(Key.F6), Symbol.SelectObject);

    /// <summary>
    ///     Gets the command that zooms the view of Revit to elements.
    /// </summary>
    public static MenuCommand ZoomToSelection { get; } = new("Zoom to Selection", new KeyGesture(Key.F7), Symbol.Location);

    /// <summary>
    ///     Gets the command that deletes elements from the model.
    /// </summary>
    public static MenuCommand Delete { get; } = new("Delete", new KeyGesture(Key.Delete), Symbol.Delete);

    /// <summary>
    ///     Gets the command that opens the page of the Revit API documentation.
    /// </summary>
    public static MenuCommand ExternalDocumentation { get; } = new("External Documentation", new KeyGesture(Key.F1));
}
