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

/// <summary>The type of a category.</summary>
public enum CategoryType { Invalid, Model, Annotation, Internal = 4, AnalyticalModel }

/// <summary>The owner of an element in a workshared document.</summary>
public enum CheckoutStatus { OwnedByCurrentUser, OwnedByOtherUser, NotOwned }

/// <summary>The shape of a duct.</summary>
public enum ConnectorProfileType { Invalid = -1, Round, Rectangular, Oval }

/// <summary>The alignment of the lines of a curtain grid.</summary>
public enum CurtainGridAlignType { NoJustify, Beginning, Center, End }

/// <summary>The symbol that separates the fraction of a number.</summary>
public enum DecimalSymbol { Dot, Comma }

/// <summary>The symbol that separates the groups of digits.</summary>
public enum DigitGroupingSymbol { Comma = 1, Dot = 0, Space = 2, Tick }

/// <summary>The graphics of a view.</summary>
public enum DisplayStyle { Undefined, Wireframe, HLR, Shading, ShadingWithEdges, Rendering, Realistic, FlatColors, RealisticWithEdges, Textures }

/// <summary>The unit system of a document.</summary>
public enum DisplayUnit { METRIC, IMPERIAL }

/// <summary>The places of the normals of a mesh.</summary>
public enum DistributionOfNormals { AtEachPoint, OnePerFace, OnEachFacet }

/// <summary>The status of an element in a phase.</summary>
public enum ElementOnPhaseStatus { None, Past, Existing, Demolished, New, Temporary, Future }

/// <summary>The kind of geometry of a reference.</summary>
public enum ElementReferenceType
{
    REFERENCE_TYPE_NONE, REFERENCE_TYPE_LINEAR, REFERENCE_TYPE_SURFACE, REFERENCE_TYPE_FOREIGN, REFERENCE_TYPE_INSTANCE, REFERENCE_TYPE_CUT_EDGE, REFERENCE_TYPE_MESH, REFERENCE_TYPE_SUBELEMENT
}

/// <summary>The layers that wrap the end of a wall.</summary>
public enum EndCapCondition { None, Exterior, Interior, NoEndCap }

/// <summary>The result of the processing of the failures.</summary>
public enum FailureProcessingResult { Continue, ProceedWithCommit, ProceedWithRollBack, WaitForUserInput }

/// <summary>The severity of a failure.</summary>
public enum FailureSeverity { None, Warning, Error, DocumentCorruption }

/// <summary>The placement of the instances of a family.</summary>
public enum FamilyPlacementType { OneLevelBased, OneLevelBasedHosted, TwoLevelsBased, ViewBased, WorkPlaneBased, CurveBased, CurveBasedDetail, CurveDrivenStructural, Adaptive, Invalid }

/// <summary>The format of an exported or imported file.</summary>
public enum ImportExportFileFormat
{
    DWG = 1, DWF, DWFX = 4, GBXML = 6, FBX, Image, DGN, Civil3D, Inventor, DXF, SAT, IFC, NWC, STL = 17, PDF = 16, AXM = 19, OBJ, STEP = 23, SKP, Rhino
}

/// <summary>The join of two walls.</summary>
public enum JoinType { None = -1, Abut, Miter, SquareOff, Extension }

/// <summary>The function of a layer.</summary>
public enum MaterialFunctionAssignment { None, Structure, Substrate, Insulation, Finish1, Finish2, Membrane = 100, StructuralDeck = 200 }

/// <summary>The side of a compound structure.</summary>
public enum ShellLayerType { Interior, Exterior }

/// <summary>The line of the walls that bounds a room.</summary>
public enum SpatialElementBoundaryLocation { Finish, Center, CoreBoundary, CoreCenter }

/// <summary>The kind of a spatial element.</summary>
public enum SpatialElementType { Room = 1, Area, Space, ElectricalLoadArea }

/// <summary>The type of the value of a parameter.</summary>
public enum StorageType { None, Integer, Double, String, ElementId }

/// <summary>The status of a transaction.</summary>
public enum TransactionStatus { Uninitialized, Started, RolledBack, Committed, Pending, Error, Proceed }

/// <summary>A system of units.</summary>
public enum UnitSystem { Metric, Imperial }

/// <summary>The detail level of a view.</summary>
public enum ViewDetailLevel { Undefined, Coarse, Medium, Fine }

/// <summary>The discipline of a view.</summary>
public enum ViewDiscipline { Architectural = 1, Structural, Mechanical = 4, Electrical = 8, Plumbing = 16, Coordination = 4095 }

/// <summary>The type of a view.</summary>
public enum ViewType
{
    Undefined, FloorPlan, EngineeringPlan = 115, AreaPlan, CeilingPlan = 2, Elevation, Section = 117, Detail, ThreeD = 4, Schedule, DraftingView = 10,
    DrawingSheet = 6, Legend = 11, Report = 8, ProjectBrowser = 7, SystemBrowser = 12, CostReport = 119, LoadsReport, PanelSchedule = 123,
    ColumnSchedule = 122, Walkthrough = 124, Rendering, SystemsAnalysisReport, Internal = 214, PressureLossReport = 121
}

/// <summary>The visibility of a geometry object.</summary>
public enum Visibility { Visible, Highlight, Contextual, Invisible }

/// <summary>The cross section of a wall.</summary>
public enum WallCrossSection { Vertical = 1, SingleSlanted = 0, Tapered = 2 }

/// <summary>The function of a wall.</summary>
public enum WallFunction { Interior, Exterior, Foundation, Retaining, Soffit, Coreshaft }

/// <summary>The kind of a wall.</summary>
public enum WallKind { Unknown = -1, Basic, Curtain, Stacked }
