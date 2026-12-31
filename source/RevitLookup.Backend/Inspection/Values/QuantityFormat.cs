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

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Represents the unit of a specification in one system of units.
/// </summary>
/// <param name="Unit">The symbol of the unit, or its name if it has no symbol.</param>
/// <param name="Accuracy">The smallest difference between two numbers in the unit that Revit shows.</param>
/// <param name="HasUnit"><see langword="false" /> if Revit shows the numbers of the specification without a unit; otherwise, <see langword="true" />.</param>
/// <param name="Convert">The function that converts a number from the internal unit.</param>
/// <param name="Format">The function that returns the text of Revit for a number in the internal unit, or <see langword="null" /> if the unit has a symbol.</param>
internal sealed record QuantityFormat(string Unit, double Accuracy, bool HasUnit, Func<double, double> Convert, Func<double, string>? Format);
