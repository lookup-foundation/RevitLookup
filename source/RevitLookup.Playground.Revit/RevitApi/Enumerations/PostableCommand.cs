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

namespace Autodesk.Revit.UI;

/// <summary>The commands that an add-in can start.</summary>
public enum PostableCommand
{
    RoofByFace, Soffit, RepeatComponent, ViewList, LinearDimensionTypes, AngularDimensionTypes, SplitElement, SpotElevation, SpotCoordinate, RoofByFootprint, RoofByExtrusion,
    RadialDimensionTypes, ReloadLatest, Render, ShowHistory, SplitSurface, DrawOnFace, DrawOnWorkPlane, GrayInactiveWorksets, ImportGBXML, ExportReportsRoomOrAreaReport, SheetIssuesOrRevisions,
    RevisionSchedule, CalloutTags, ElevationTags, SectionTags, FloorByFaceFloor, HideCategory, RunInterferenceCheck, SpecifyCoordinatesAtPoint, ExportIFC, SystemBrowser,
    PublishDWGToAutodeskBuzzsaw, PublishDWFToAutodeskBuzzsaw, PublishDXFToAutodeskBuzzsaw, PublishDGNToAutodeskBuzzsaw, ResetAnalyticalModel, PublishSATToAutodeskBuzzsaw,
    ExportOptionsIFCOptions, TypeProperties, ExportDWFOrDWFx, ExportCADFormatsDWG, ExportCADFormatsDXF, ExportCADFormatsDGN, ExportCADFormatsACIS_SAT, ExportCADFormatsSTL, RelinquishAllMine,
    MaterialTakeoff, DWFMarkup, ImportTypes, ExportExportTypes, CheckMemberSupports, AnalyticalConsistencyChecks, KeynoteLegend, KeynotingSettings, OpenBuildingComponent, Web, TopChord,
    BottomChord, TogglePropertiesPalette, StatusBarWorksets, StatusBarDesignOptions, ReinforcementNumbers, FamilyCategoryAndParameters, ExportImagesandAnimationsWalkthrough,
    ExportImagesandAnimationsSolarStudy, SunSettings, Grid, ArchitecturalWall, Door, Window, Delete, Space, SpaceTag, SpaceSeparator, Level, FramingElevation, ArchitecturalFloor, Stair,
    ArchitecturalColumn, MirrorProject, RotateProjectNorth, Rotate, MirrorPickAxis, LineWeights, ObjectStyles, AnalysisDisplayStyles, Snaps, ProjectUnits, StructuralPlan, FloorPlan, Section,
    Camera, ProjectBrowser, NewSheet, ImportCAD, LinkCAD, PointCloud, LoadShapes, NewConceptualMass, Pin, Unpin, SolidExtrusion, PlaceAComponent, ModelLine, StairPath, ReferencePlane, Control,
    Filters, TemporaryDimensions, LinePatterns, Array, Move, Copy, PlaceView, Text, NewTitleBlock, AutomaticCeiling, FillPatterns, Default3DView, Label, VisibilityOrGraphics, ViewRange,
    Opening, ActivateView, Materials, DeactivateView, MaterialAssets, DecalTypes, Options, Room, CurtainGrid, CurtainWallMullion, FamilyTypes, FilledRegion, RoomTag, Align, Symbol,
    DuplicateView, ExportOptionsExportSetupsDGN, ExportOptionsExportSetupsDWGOrDXF, ColorFillLegend, BuildingElevation, JoinOrUnjoinRoof, SolidBlend, ManageLinks, SolidRevolve,
    ScheduleOrQuantities, Callout, SolidSweep, CreateGroup, Ramp, RoomSeparator, AlignedToCurrentView, AlignedToPickedLevel, WallJoins, StartingView, AlignedToSelectedLevels, TagByCategory,
    AlignedToSelectedViews, LoadedTagsAndSymbols, NewAnnotationSymbol, AlignedToSamePlace, SpotSlopeTypes, Arrowheads, SpotElevationTypes, SpotCoordinateTypes, ReviewWarnings, LineStyles,
    ReflectedCeilingPlan, DetailLevel, VoidExtrusion, VoidBlend, VoidRevolve, VoidSweep, CutGeometry, UncutGeometry, PlaceDetailGroup, OverrideByCategory, DetailComponent, DetailLine,
    Insulation, CreateSimilar, Worksets, Phases, PropertyLine, BuildingPad, MatchTypeProperties, ScopeBox, Linework, SetWorkPlane, DraftingView, Legend, Demolish, RevisionCloud,
    SynchronizeAndModifySettings, ProjectInformation, ModelInPlace, SheetList, AreaPlan, GradedRegion, Toposurface, ManageImages, ApplyTemplatePropertiesToCurrentView, RevealWall, SweepWall,
    Paint, RemovePaint, NoteBlock, ModelText, ShowHiddenLinesByElement, RemoveHiddenLinesByElement, ManageViewTemplates, CreateTemplateFromCurrentView, RestoreBackup, ExportODBCDatabase,
    LoadAsGroup, SaveAsLibraryGroup, ParkingComponent, TransferProjectStandards, SymbolicLine, CutProfile, ExportReportsSchedule, CloseInactiveViews, AreaTag, AreaBoundary, Area, JoinGeometry,
    UnjoinGeometry, SwitchJoinOrder, TagAllNotTagged, MergeSurfaces, SharedParameters, LegendComponent, Offset, PurgeUnused, PlaceDecal, RebarLine, LabelContours, SplitWithGap, ThinLines,
    LinkRevit, ExportImagesandAnimationsImage, ProjectParameters, RelocateProject, RotateTrueNorth, DuplicateWithDetailing, Location, AcquireCoordinates, ReportSharedCoordinates,
    IdsOfSelection, SelectById, PublishCoordinates, PlanRegion, BrowserOrganization, Matchline, ViewReference, DesignOptions, AddToSet, PickToEdit, EditingRequests, SaveAsLibraryFamily,
    Subregion, Railing, Beam, Brace, StructuralColumn, StructuralWall, SpanDirectionSymbol, StructuralFloor, Scale, Loads, StructuralSettings, ReferenceLine, RebarCoverSettings,
    ShowMassFormAndFloors, CurtainSystemByFace, WallByFaceWall, ShowMassByViewSettings, ShowMassSurfaceTypes, ShowMassZonesAndShades, StructuralRebar, UseCurrentProject, SelectLink, Wall,
    Isolated, MaterialTag, CoordinationSettings, Slab, ElementKeynote, MaterialKeynote, UserKeynote, LoadSelection, SaveSelection, EditSelection, MultiCategoryTag, BoundaryConditions,
    StructuralPathReinforcement, PathReinforcementSymbol, OpeningByFace, VerticalOpening, DormerOpening, WallOpening, ShaftOpening, SpotSlope, HideElements, OverrideByElement, OverrideByFilter,
    DuplicateAsDependent, MaskingRegion, MajorSegment, ReinforcementSettings, ExportFBX, RecentFiles, CreateParts, ViewCube, BeamAnnotations, AllowableBarTypes, MacroManager, MacroSecurity,
    NavigationBar, ExportBuildingSite, FormWorkPlaneView, ReconcileHosting, SplitFace, AdjustAnalyticalModel, DiameterDimension, DiameterDimensionTypes, StructuralFabricArea,
    FabricReinforcementSymbol, PlaceOnHost, DuctPressureLossReport, PipePressureLossReport, OpenSampleFiles, SingleFabricSheetPlacement, AlignedMultiRebarAnnotation, LinearMultiRebarAnnotation,
    FabricationSettings, LinkIFC, SelectionBox, DuctAccessory, AirTerminal, Duct, MechanicalEquipment, DuctFitting, FlexDuct, ConvertToFlexDuct, DuctLegend, PanelSchedules, ElectricalSettings,
    LoadClassifications, LightingFixture, ElectricalEquipment, ElectricalFixture, CheckCircuits, DemandFactors, Pipe, FlexPipe, PipeFitting, PipeAccessory, ArcWire, PipeLegend,
    CheckPipeSystems, CheckDuctSystems, MechanicalSettings, PlumbingFixture, HeatingAndCoolingLoads, Sprinkler, ElectricalConnector, DuctConnector, PipeConnector, Zone,
    BuildingOrSpaceTypeSettings, ChamferedWire, SplineWire, Communication, Data, FireAlarm, Lighting, NurseCall, Security, Telephone, CableTrayConnector, ConduitConnector, CableTrayFitting,
    ConduitFitting, CableTray, Conduit, ManageTemplates, EditATemplate, ParallelConduits, DuctPlaceholder, PipePlaceholder, ParallelPipes, ShowDisconnects, SiteComponent,
    AreaAndVolumeComputations, ShowWorkPlane, Fascia, Gutter, SlabEdgeFloor, CheckSpelling, RepeatingDetailComponent, InsertViewsFromFile, Insert2DElementsFromFile, SaveAsLibraryView,
    AutomaticBeamSystem, PlaceMass, InPlaceMass, SynchronizeNow, ExportGBXML, StructuralTrusses, ShowLastReport, GraphicalColumnSchedule, ApplyCoping, RemoveCoping, BeamSystemSymbol,
    StructuralAreaReinforcement, AreaReinforcementSymbol, SolidSweptBlend, VoidSweptBlend, EditRebarCover, ColorSchemes, TrimOrExtendToCorner, TrimOrExtendSingleElement,
    TrimOrExtendMultipleElements, AlignedDimension, LinearDimension, AngularDimension, RadialDimension, ArcLengthDimension, MeasureBetweenTwoReferences, MeasureAlongAnElement, MirrorDrawAxis,
    KeyboardShortcuts, BeamOrColumnJoins, SaveAsTemplate, HalftoneOrUnderlay, StairBySketch, LoadCases, LoadCombinations, FindOrReplace, EnergySettings, RunEnergySimulation, ResultsAndCompare,
    ExportMassModelGBXML, GuideGrid, CreateAssembly, StairTreadOrRiserNumber, ManageConnectionToARevitServerAccelerator, RenderInCloud, RenderGallery, ShowEnergyModel, DisplaceElements,
    AssemblyCode, FabricationPart, Playlist, OpenRevitFile, Close, Save, SaveAsProject, PrintSetup, Print, PrintPreview, CopyToClipboard, CutToClipboard, PasteFromClipboard, TabViews,
    TileViews, ExitRevit, StatusBar, Redo, Undo, ModelBrowserContainer, NewRevitFile, OpenFamilyFile, NewFamilyFile, LoadAsGroupIntoOpenProjects, LoadIntoProject, ConnectionSettings,
    StructuralConnection, ShowWarningsInViews, AlignmentStation, AlignmentStationSet, ExportPDF, ExportCADFormatsOBJ, OpenIFC, OpenIFCOptions, ShapeStatus, CoordinationModel, NewFamily,
    LoadAutodeskFamily, Walkthrough, NewProject, AlignmentStationLabelTypes, ImportImage, ImportPDF, TitleBlock, CopyMonitorUseCurrentProject, CopyMonitorSelectLink,
    CoordinationReviewUseCurrentProject, CoordinationSelectLink, ToggleRevealHiddenElementsMode, OpenFamily, PlaceOnStairOrRamp, LinkFormit, StructuralRebarCoupler, PAndIDModeler,
    PAndIDSettings, TogglePAndIDModelerBrowser, MultiPointRouting, SystemZone, SaveAsFamily, Multiplanar, OpenProject, Generate, CreateEnergyModel, GlobalParameters, Collaborate,
    CollaborateInCloud, ManageCloudModels, PublishSettings, RevealObstacles, PathOfTravel, MultipleValuesIndication, MultiplePaths, OneWayIndicator, PeopleContent, SpatialGrid,
    LoadFamilyIntoProjectAndClose, LoadRebarShapeIntoProjectAndClose, Dynamo, DeleteEnergyModel, Shorten, CopeSkewed, CornerCut, Welds, Plate, Bolts, Holes, Anchors, ShearStuds, ContourCut,
    Cope, Miter, SawCutFlange, SawCutWeb, CutThrough, CutBy, ToggleHome, SaveAsCloudModel, SystemsAnalysis, LinkPDF, LinkImage, BatchPrint, WorksharingMonitor, SharedViews,
    ResetSharedCoordinates, GenerateAnalysis, ViewAnalysis, OpenCloudModel, SpaceNaming, DynamoPlayer, RepairCentralModel, LinkTopography, Optimize, PickAPlane, ParametersService,
    ActivateControlsAndDimensions, ShowWorksharingMakeEditableControls, CreateAnAreaBasedLoad, AreaBasedLoadBoundary, EquipmentLoad, ShowBoundaryOpenEnds, MechanicalControlDevice,
    PlumbingEquipment, HideBoundaryOpenEnds, CreateAnalyticalLink, BoundaryConditionsSettings, AnalyticalMember, ElectricalAnalyticalLoadTypeSettings, DynamoPlayerForSteel, PanelByBoundary,
    AnalyticalAutomation, PanelByExtrusion, InsertCoupler, MEPFabricationDuctworkStiffener, AnalyticalLink, LoadsScalingDisplay, Toposolid, CreateFromImport, RebarBendingDetail,
    CoordinationModelLocal, CoordinationModelAutodeskDocs, PropertyLineData, PDF, CanvasTheme, ExportCADFormatsSTEP, ReCenterReference, LoadCasesDisplay, LoadCasesAndCombinations,
    CoordinationModelChanges, ToposolidByFace, OperatingSchedules, ToposolidSmoothShading, LaunchAsApp, LaunchInBrowser, LaunchInDockedWindow, SubstitutionSettings, AddInsManager, ZoneBySketch,
    ZoneBySpace, AutomationCustomization, BuildingOperatingSchedules, ElectricalConductorAndCableSettings, TopographyCutVoidStability, RunPhysicalToAnalyticalForBuildings,
    RunAnalyticalToPhysicalForBuildings, ManageScenarios, WindEstimate, MEPSizingCalculator, AnalysesAndHistory, WindSimulation, MicroClimate, DaylightPotential, EnergyModelGuide,
    ContextualData, Issues, CutProfileOnFace, CutProfileOnBoundaryBetweenFaces, ShapeDrivenRebar, MorphedFreeFormRebar, PathFreeFormRebar, AutodeskAssistant, ShowConnectorControls,
    EnergyModelSettings, ExploreOutcomes, CreateStudy, Sketch3D, Numbering, IsolateAnnotations, TagByExample
}
