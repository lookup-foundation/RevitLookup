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

namespace Autodesk.Revit.DB;

/// <summary>The end of a wall that is attached to another element.</summary>
public enum AttachmentLocation { Base, Top }

/// <summary>The symbol that separates the fraction of a number.</summary>
public enum DecimalSymbol { Dot, Comma }

/// <summary>The kind of geometry of a reference.</summary>
public enum ElementReferenceType
{
    REFERENCE_TYPE_NONE, REFERENCE_TYPE_LINEAR, REFERENCE_TYPE_SURFACE, REFERENCE_TYPE_SUBELEMENT
}

/// <summary>The result of the processing of the failures.</summary>
public enum FailureProcessingResult { Continue, ProceedWithRollBack }

/// <summary>The severity of a failure.</summary>
public enum FailureSeverity { None, Warning, Error, DocumentCorruption }

/// <summary>The format of an exported or imported file.</summary>
public enum ImportExportFileFormat
{
    DWG = 1, DGN = 9, DXF = 12, IFC = 14
}

/// <summary>The type of the value of a parameter.</summary>
public enum StorageType { None, Integer, Double, String, ElementId }

/// <summary>The status of a transaction.</summary>
public enum TransactionStatus { Uninitialized, Started, RolledBack, Committed, Pending, Error, Proceed }

/// <summary>The detail level of a view.</summary>
public enum ViewDetailLevel { Undefined, Coarse, Medium, Fine }

/// <summary>The cross section of a wall.</summary>
public enum WallCrossSection { Vertical = 1, SingleSlanted = 0, Tapered = 2 }

/// <summary>The kind of a wall.</summary>
public enum WallKind { Unknown = -1, Basic, Curtain, Stacked }
