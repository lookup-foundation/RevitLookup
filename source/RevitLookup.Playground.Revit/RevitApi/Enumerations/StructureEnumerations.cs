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

namespace Autodesk.Revit.DB.Structure;

/// <summary>The structural material of a family.</summary>
public enum StructuralMaterialType { Undefined, Steel, Concrete, Wood, Other, PrecastConcrete, Generic, Aluminum }

/// <summary>The structural role of an instance.</summary>
public enum StructuralType { NonStructural, Beam, Brace, Column, Footing, UnknownFraming }

/// <summary>The structural usage of a wall.</summary>
public enum StructuralWallUsage { NonBearing, Bearing, Shear, Combined }
