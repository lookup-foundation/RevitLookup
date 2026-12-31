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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Represents the declaration of a parameter.
/// </summary>
/// <param name="Group">The group in the language of Revit.</param>
/// <param name="BuiltInParameter">The name in <c>BuiltInParameter</c>, or <see langword="null" /> if the parameter isn't a built-in one.</param>
/// <param name="Guid">The GUID, or <see langword="null" /> if the parameter isn't shared.</param>
/// <param name="Storage">The data that the parameter stores.</param>
/// <param name="ValueType">The type of the value in the Revit API.</param>
/// <param name="IsReadOnly"><see langword="true" /> if a person can't change the value; otherwise, <see langword="false" />.</param>
internal sealed record ParameterDefinition(string Group, string? BuiltInParameter, Guid? Guid, ParameterStorage Storage, Type ValueType, bool IsReadOnly);
