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

using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Objects.Copying;

namespace RevitLookup.Desktop.Sections.Settings.CommandLine;

/// <summary>
///     Represents a task that a person can do in a terminal.
/// </summary>
/// <param name="Icon">The icon of the task.</param>
/// <param name="Name">The name of the task.</param>
/// <param name="Text">The command with arguments.</param>
/// <param name="Confirmation">The icon that confirms a copy of the command.</param>
internal sealed record CommandExample(Symbol Icon, string Name, string Text, CopyConfirmation Confirmation);
