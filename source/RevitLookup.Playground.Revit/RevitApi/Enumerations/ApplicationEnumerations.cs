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

namespace Autodesk.Revit.ApplicationServices;

/// <summary>The language of Revit.</summary>
public enum LanguageType
{
    Unknown = -1, English_USA, German, Spanish, French, Italian, Dutch, Chinese_Simplified, Chinese_Traditional, Japanese, Korean, Russian, Czech,
    Polish, Hungarian, Brazilian_Portuguese, English_GB
}

/// <summary>The product of Autodesk.</summary>
public enum ProductType { Architecture, Structure, MEP, Revit, LT, Unknown }
