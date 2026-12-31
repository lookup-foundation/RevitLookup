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

using RevitLookup.Backend.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Represents the value that a parameter stores.
/// </summary>
/// <param name="Storage">The data that the parameter stores.</param>
/// <param name="Value">The <see cref="string" />, the <see cref="double" /> in the internal unit, the <see cref="int" />, or the ID of the Revit API. The value is <see langword="null" /> if the parameter has none.</param>
/// <param name="Specification">The specification for <see cref="IRevitUnits{TDocument}" />, or <see langword="null" /> if the parameter isn't a number with a unit.</param>
internal readonly record struct ParameterContent(ParameterStorage Storage, object? Value, object? Specification);
