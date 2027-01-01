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

namespace RevitLookup.Playground.Revit.ControlPanel.Revit;

/// <summary>
///     Represents a feature of RevitLookup that requires a version of Revit.
/// </summary>
/// <param name="Name">The name of the feature.</param>
/// <param name="IsAvailable"><see langword="true" /> if the selected version supports the feature; otherwise, <see langword="false" />.</param>
internal sealed record RevitFeature(string Name, bool IsAvailable);
