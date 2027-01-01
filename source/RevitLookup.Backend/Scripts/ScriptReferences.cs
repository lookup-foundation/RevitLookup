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

#if NET
using System.Reflection;

namespace RevitLookup.Backend.Scripts;

/// <summary>
///     Represents the Revit API that a script compiles against and calls.
/// </summary>
/// <param name="RevitVersion">The year in the name of the Revit version.</param>
/// <param name="Assemblies">The assemblies of the Revit API in this process.</param>
public sealed record ScriptReferences(string RevitVersion, params IReadOnlyList<Assembly> Assemblies);
#endif
