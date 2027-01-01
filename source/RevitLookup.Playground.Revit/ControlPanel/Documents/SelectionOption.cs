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

using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.ControlPanel.Documents;

/// <summary>
///     Represents an option for the elements that a person selects in the active project.
/// </summary>
/// <param name="Name">The text of the option.</param>
/// <param name="Find">The function that finds the elements in a document.</param>
internal sealed record SelectionOption(string Name, Func<SampleDocument, IEnumerable<SampleElement>> Find);
