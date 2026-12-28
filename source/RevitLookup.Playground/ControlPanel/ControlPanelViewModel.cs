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

namespace RevitLookup.Playground.ControlPanel;

/// <summary>
///     Represents the control panel of the emulated Revit.
/// </summary>
/// <param name="commands">The commands on the ribbon.</param>
/// <param name="document">The document in Revit.</param>
/// <param name="revit">The settings and the state of Revit.</param>
internal sealed class ControlPanelViewModel(CommandsViewModel commands, DocumentViewModel document, RevitViewModel revit)
{
    /// <summary>
    ///     Gets the commands on the ribbon.
    /// </summary>
    public CommandsViewModel Commands { get; } = commands;

    /// <summary>
    ///     Gets the document in Revit.
    /// </summary>
    public DocumentViewModel Document { get; } = document;

    /// <summary>
    ///     Gets the settings and the state of Revit.
    /// </summary>
    public RevitViewModel Revit { get; } = revit;
}
