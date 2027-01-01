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

namespace RevitLookup.Desktop.Sections.Modules;

/// <summary>
///     Represents a choice of the filter by the load context.
/// </summary>
/// <param name="Name">The text of the choice.</param>
/// <param name="LoadContext">The name of the load context, or <see langword="null" /> for all of them.</param>
/// <param name="Count">The number of the assemblies.</param>
internal sealed record LoadContextFilter(string Name, string? LoadContext, int Count);
