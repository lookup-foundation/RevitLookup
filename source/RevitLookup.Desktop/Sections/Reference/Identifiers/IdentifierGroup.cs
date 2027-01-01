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

namespace RevitLookup.Desktop.Sections.Reference.Identifiers;

/// <summary>
///     Represents a class of the Revit API with its identifiers.
/// </summary>
/// <param name="Name">The name of the class.</param>
/// <param name="Identifiers">The identifiers in the order of their declaration.</param>
internal sealed record IdentifierGroup(string Name, IReadOnlyList<IdentifierRow> Identifiers);
