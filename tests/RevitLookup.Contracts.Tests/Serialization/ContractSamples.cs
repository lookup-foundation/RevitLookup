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

using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Contracts.Tests.Serialization;

/// <summary>
///     Contains a value of every contract type with its JSON.
/// </summary>
/// <remarks>.NET Framework writes 17 digits of a number that isn't a sum of powers of two, for example <c>0.021000000000000001</c>.</remarks>
internal static class ContractSamples
{
    private static readonly OpenDocument Tower = new() { Id = "d:1", Name = "Tower.rvt", IsActive = true };

    private static readonly OpenSession Revit = new() { ProcessId = 13924, RevitVersion = "2027", Documents = [Tower] };

    private const string RevitJson = """{"processId":13924,"revitVersion":"2027","documents":[{"id":"d:1","name":"Tower.rvt","isActive":true}]}""";

    private static readonly QuantityValue Quantity = new() { Value = 3048, Unit = "mm", InternalValue = 10, Text = "3048 mm" };

    private const string QuantityJson = """{"value":3048,"unit":"mm","internalValue":10,"text":"3048 mm"}""";

    private static readonly InspectedMember WallType = new()
    {
        Kind = MemberKind.Property,
        Name = "WallType",
        DeclaringType = "Autodesk.Revit.DB.Wall",
        ReturnType = "Autodesk.Revit.DB.WallType",
        CanWrite = true,
        State = MemberState.Evaluated,
        Value = new ObjectValue { ObjectId = "o:42", Text = "Interior - Partition, ID6515" },
        ComputationMilliseconds = 0.25,
        AllocatedBytes = 312
    };

    private const string WallTypeJson = """{"kind":"property","name":"WallType","declaringType":"Autodesk.Revit.DB.Wall","returnType":"Autodesk.Revit.DB.WallType","canWrite":true,"state":"evaluated","value":{"kind":"object","objectId":"o:42","text":"Interior - Partition, ID6515"},"computationMilliseconds":0.25,"allocatedBytes":312}""";

    private static readonly InspectedObject Wall = new()
    {
        ObjectId = "o:41",
        Path = "850211",
        Name = "Interior - Partition",
        Description = "850211",
        Type = "Autodesk.Revit.DB.Wall",
        BaseTypes = ["Autodesk.Revit.DB.HostObject", "Autodesk.Revit.DB.Element"],
        Element = new ElementReference { DocumentId = "d:1", ElementId = 850211 },
        PreviewKind = PreviewKind.CompoundStructure,
        Actions = [new ObjectAction { Id = "delete", Name = "Delete", Shortcut = "Delete", CanExecute = true, ChangesModel = true }]
    };

    private const string WallJson = """{"objectId":"o:41","path":"850211","name":"Interior - Partition","description":"850211","type":"Autodesk.Revit.DB.Wall","baseTypes":["Autodesk.Revit.DB.HostObject","Autodesk.Revit.DB.Element"],"element":{"documentId":"d:1","elementId":850211},"previewKind":"compoundStructure","actions":[{"id":"delete","name":"Delete","shortcut":"Delete","canExecute":true,"changesModel":true}]}""";

    /// <summary>
    ///     Returns the samples of the requests, the responses, the events, and the errors.
    /// </summary>
    public static IEnumerable<(object Contract, string Json)> Messages()
    {
        yield return (new InitializeRequest { ProtocolVersion = "1.0", ProductVersion = "2027.1.0" }, """{"protocolVersion":"1.0","productVersion":"2027.1.0"}""");
        yield return (new InitializeResult { ProtocolVersion = "1.0", ProductVersion = "2027.1.0", RevitVersion = "2027", Language = "en-US", Capabilities = [RevitCapability.UserInterface, RevitCapability.Theme, RevitCapability.GeometrySelection, RevitCapability.Scripts], Documents = [Tower], Theme = RevitTheme.Dark, BackgroundColor = "#000000" }, """{"protocolVersion":"1.0","productVersion":"2027.1.0","revitVersion":"2027","language":"en-US","capabilities":["userInterface","theme","geometrySelection","scripts"],"documents":[{"id":"d:1","name":"Tower.rvt","isActive":true}],"theme":"dark","backgroundColor":"#000000"}""");
        yield return (new SessionState { Documents = [Tower], WaitReason = WaitReason.DialogOpen, Theme = RevitTheme.Light, BackgroundColor = "#FFFFFF" }, """{"documents":[{"id":"d:1","name":"Tower.rvt","isActive":true}],"waitReason":"dialogOpen","theme":"light","backgroundColor":"#FFFFFF"}""");
        yield return (Tower, """{"id":"d:1","name":"Tower.rvt","isActive":true}""");
        yield return (new WindowRequest { DocumentId = "d:1", ObjectIds = ["o:41"] }, """{"documentId":"d:1","objectIds":["o:41"]}""");

        yield return (new GetRootsRequest { Grouping = TreeGrouping.Category }, """{"grouping":"category"}""");
        yield return (new GetChildrenRequest { RowId = "r:7", Skip = 100, Take = 50 }, """{"rowId":"r:7","skip":100,"take":50}""");
        yield return (new GetObjectsRequest { RowId = "r:7" }, """{"rowId":"r:7"}""");
        yield return (new GetObjectsResult { ObjectIds = ["o:41", "o:42", "o:43"], Groups = [new ObjectGroup { RowId = "r:8", Name = "Interior - Partition", ObjectCount = 2 }] }, """{"objectIds":["o:41","o:42","o:43"],"groups":[{"rowId":"r:8","name":"Interior - Partition","objectCount":2}]}""");
        yield return (new GetBranchesRequest { ObjectIds = ["o:57", "o:58"], Grouping = TreeGrouping.Level }, """{"objectIds":["o:57","o:58"],"grouping":"level"}""");
        yield return (new GetBranchesResult { Branches = [new ObjectBranch { Rows = [new BranchRow { Index = 0, RowId = "r:1" }, new BranchRow { Index = 214, RowId = "r:8" }] }, new ObjectBranch { Rows = [] }] }, """{"branches":[{"rows":[{"index":0,"rowId":"r:1"},{"index":214,"rowId":"r:8"}]},{"rows":[]}]}""");
        yield return (new FindRowsRequest { Text = "wall", Skip = 0, Take = 50 }, """{"text":"wall","skip":0,"take":50}""");
        yield return (new TreeRows { Rows = [new TreeRow { RowId = "r:1", Name = "Tower.rvt", ObjectId = "o:1", DocumentId = "d:1", HasChildren = true }, new TreeRow { RowId = "r:6", Name = "Interior", Description = "4", HasChildren = true, ChildCount = 1 }, new TreeRow { RowId = "r:8", Name = "Interior - Partition", Description = "850211", ObjectId = "o:41", HasChildren = false, ChildCount = 0 }], Skip = 100, TotalCount = 103 }, """{"rows":[{"rowId":"r:1","name":"Tower.rvt","objectId":"o:1","documentId":"d:1","hasChildren":true},{"rowId":"r:6","name":"Interior","description":"4","hasChildren":true,"childCount":1},{"rowId":"r:8","name":"Interior - Partition","description":"850211","objectId":"o:41","hasChildren":false,"childCount":0}],"skip":100,"totalCount":103}""");

        yield return (new OpenObjectRequest { Path = "850211.WallType", DocumentId = "d:1", Units = QuantityUnits.Metric }, """{"path":"850211.WallType","documentId":"d:1","units":"metric"}""");
        yield return (Wall, WallJson);
        yield return (new InspectedObject { ObjectId = "o:60", Path = "PerformanceAdviser.GetAllRuleIds()", Name = "Rules", Summary = "The rules of the performance adviser.", ItemCount = 16, Type = "System.Collections.Generic.List`1", BaseTypes = [], Actions = [] }, """{"objectId":"o:60","path":"PerformanceAdviser.GetAllRuleIds()","name":"Rules","summary":"The rules of the performance adviser.","type":"System.Collections.Generic.List\u00601","baseTypes":[],"itemCount":16,"actions":[]}""");
        yield return (new InspectedObject { ObjectId = "o:52", Path = "Document.Areas[0]", Name = "[Room 001, Face]", Key = "\"Room 001\"", Value = new ObjectValue { ObjectId = "o:52", Text = "Face, 3048 mm", Quantity = Quantity }, Type = "System.Object", BaseTypes = [], Actions = [] }, $$"""{"objectId":"o:52","path":"Document.Areas[0]","name":"[Room 001, Face]","key":"\u0022Room 001\u0022","value":{"kind":"object","objectId":"o:52","quantity":{{QuantityJson}},"text":"Face, 3048 mm"},"type":"System.Object","baseTypes":[],"actions":[]}""");
        yield return (new InspectedObject { ObjectId = "o:53", Path = "850211.GetMaterialArea()[1]", Name = "ArgumentException", Key = "\"Paint\"", Description = "Paint", Exception = new MemberException { Type = "Autodesk.Revit.Exceptions.ArgumentException", Message = "The element has no paint." }, Type = "System.Object", BaseTypes = [], Actions = [] }, """{"objectId":"o:53","path":"850211.GetMaterialArea()[1]","name":"ArgumentException","key":"\u0022Paint\u0022","description":"Paint","exception":{"type":"Autodesk.Revit.Exceptions.ArgumentException","message":"The element has no paint."},"type":"System.Object","baseTypes":[],"actions":[]}""");
        yield return (new DescribeObjectsRequest { ObjectIds = ["o:41"], Units = QuantityUnits.Imperial }, """{"objectIds":["o:41"],"units":"imperial"}""");
        yield return (new DescribeObjectsResult { Objects = [Wall] }, $$"""{"objects":[{{WallJson}}]}""");
        yield return (new GetItemsRequest { ObjectId = "o:50" }, """{"objectId":"o:50"}""");
        yield return (new GetItemsResult { ObjectIds = ["o:51", "o:52"], AreVariants = false }, """{"objectIds":["o:51","o:52"],"areVariants":false}""");
        yield return (new GetMembersRequest { ObjectId = "o:41", Filter = new MemberFilter { IncludeFields = true, IncludePrivateMembers = true, IncludeRootMembers = true, IncludeStaticMembers = true, IncludeUnsupported = true } }, """{"objectId":"o:41","filter":{"includeFields":true,"includePrivateMembers":true,"includeRootMembers":true,"includeStaticMembers":true,"includeUnsupported":true}}""");
        yield return (new InspectedMembers { ObjectId = "o:41", Members = [WallType] }, $$"""{"objectId":"o:41","members":[{{WallTypeJson}}]}""");
        yield return (new ReadMembersRequest { ObjectIds = ["o:41"], MemberPaths = ["WallType.Name"], MaxItemCount = 10, MaxTextLength = 1000, TimeLimitMilliseconds = 100, Units = QuantityUnits.Imperial }, """{"objectIds":["o:41"],"memberPaths":["WallType.Name"],"maxItemCount":10,"maxTextLength":1000,"timeLimitMilliseconds":100,"units":"imperial"}""");
        yield return (new ReadMembersResult { Objects = [new InspectedMembers { ObjectId = "o:41", Members = [WallType] }] }, $$"""{"objects":[{"objectId":"o:41","members":[{{WallTypeJson}}]}]}""");
        yield return (new EvaluateMemberRequest { ObjectId = "o:41", MemberName = "GetMaterialIds", ParameterTypes = ["System.Boolean"], Arguments = ["true"], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000, Units = QuantityUnits.Metric }, """{"objectId":"o:41","memberName":"GetMaterialIds","parameterTypes":["System.Boolean"],"arguments":["true"],"isInTransaction":false,"maxItemCount":3,"maxTextLength":1000,"units":"metric"}""");
        yield return (WallType, WallTypeJson);
        yield return (new InspectedMember { Kind = MemberKind.Method, Name = "GetMaterialIds", DeclaringType = "Autodesk.Revit.DB.Element", ReturnType = "System.Collections.Generic.ICollection`1", Attributes = [MemberAttribute.Static, MemberAttribute.Private], CanWrite = false, TypeParameters = ["TMaterial"], Parameters = [new MemberParameter { Kind = ArgumentKind.Boolean, IsCollection = true, Name = "returnPaintMaterials", Type = "System.Boolean", DefaultValue = "false", Options = ["false", "true"] }], Options = ["None"], State = MemberState.Failed, Exception = new MemberException { Type = "System.InvalidOperationException", Message = "The element is deleted." } }, """{"kind":"method","name":"GetMaterialIds","declaringType":"Autodesk.Revit.DB.Element","returnType":"System.Collections.Generic.ICollection\u00601","attributes":["static","private"],"canWrite":false,"typeParameters":["TMaterial"],"parameters":[{"kind":"boolean","isCollection":true,"name":"returnPaintMaterials","type":"System.Boolean","defaultValue":"false","options":["false","true"]}],"options":["None"],"state":"failed","exception":{"type":"System.InvalidOperationException","message":"The element is deleted."}}""");
        yield return (new InspectedMember { Kind = MemberKind.Parameter, Name = "Length", Group = "Dimensions", BuiltInParameter = "CURVE_ELEM_LENGTH", DeclaringType = "Autodesk.Revit.DB.Wall", ReturnType = "System.Double", CanWrite = false, State = MemberState.Pending }, """{"kind":"parameter","name":"Length","group":"Dimensions","builtInParameter":"CURVE_ELEM_LENGTH","declaringType":"Autodesk.Revit.DB.Wall","returnType":"System.Double","canWrite":false,"state":"pending"}""");
        yield return (new InspectedMember { Kind = MemberKind.Parameter, Name = "Fire Compartment", Group = "Construction", Guid = Guid.Parse("8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94"), DeclaringType = "Autodesk.Revit.DB.Wall", ReturnType = "System.String", CanWrite = true, State = MemberState.Pending }, """{"kind":"parameter","name":"Fire Compartment","group":"Construction","guid":"8d6b4f0a-3c52-4e1b-9a77-2f5e6c1d0b94","declaringType":"Autodesk.Revit.DB.Wall","returnType":"System.String","canWrite":true,"state":"pending"}""");
        yield return (new GetPreviewRequest { ObjectId = "o:42" }, """{"objectId":"o:42","units":"project"}""");
        yield return (new GetPreviewRequest { ObjectId = "o:42", MaxWidthPixels = 556, MaxHeightPixels = 316, Units = QuantityUnits.Metric }, """{"objectId":"o:42","maxWidthPixels":556,"maxHeightPixels":316,"units":"metric"}""");
        yield return (new ConvertNumberRequest { ObjectId = "o:41", Value = 0.5, Units = QuantityUnits.Imperial }, """{"objectId":"o:41","value":0.5,"units":"imperial"}""");
        yield return (new ConvertNumberResult { Length = new QuantityValue { Value = 0.5, Unit = "Feet and fractional inches", InternalValue = 0.5, Text = "0' - 6\"" }, Area = new QuantityValue { Value = 0.5, Unit = "SF", InternalValue = 0.5, Text = "0.5 SF" }, Volume = new QuantityValue { Value = 0.5, Unit = "CF", InternalValue = 0.5, Text = "0.5 CF" }, Angle = new QuantityValue { Value = 28.75, Unit = "\u00B0", InternalValue = 0.5, Text = "28.75\u00B0" } }, """{"length":{"value":0.5,"unit":"Feet and fractional inches","internalValue":0.5,"text":"0\u0027 - 6\u0022"},"area":{"value":0.5,"unit":"SF","internalValue":0.5,"text":"0.5 SF"},"volume":{"value":0.5,"unit":"CF","internalValue":0.5,"text":"0.5 CF"},"angle":{"value":28.75,"unit":"\u00B0","internalValue":0.5,"text":"28.75\u00B0"}}""");
        yield return (new ReleaseObjectsRequest { ObjectIds = ["o:41", "o:42"] }, """{"objectIds":["o:41","o:42"]}""");

        yield return (new FindElementsRequest { DocumentId = "d:1", Text = "Partition", Category = "Walls", Class = "Wall", Level = "Level 1", Parameter = "ALL_MODEL_MARK", Conditions = ["Length = 5000"], Skip = 0, Take = 20 }, """{"documentId":"d:1","text":"Partition","category":"Walls","class":"Wall","level":"Level 1","parameter":"ALL_MODEL_MARK","conditions":["Length = 5000"],"skip":0,"take":20}""");
        yield return (new FindElementsResult { Objects = [Wall], Skip = 0, TotalCount = 1 }, $$"""{"objects":[{{WallJson}}],"skip":0,"totalCount":1}""");

        yield return (new WriteMembersRequest { Changes = [new MemberChange { ObjectId = "o:41", MemberPath = "WallType", Value = "6515" }], MaxItemCount = 3, MaxTextLength = 1000 }, """{"changes":[{"objectId":"o:41","memberPath":"WallType","value":"6515"}],"maxItemCount":3,"maxTextLength":1000}""");
        yield return (new WriteMembersResult { Objects = [new InspectedMembers { ObjectId = "o:41", Members = [WallType] }], Warnings = ["The walls overlap."] }, $$"""{"objects":[{"objectId":"o:41","members":[{{WallTypeJson}}]}],"warnings":["The walls overlap."]}""");
        yield return (new DeleteElementsRequest { ObjectIds = ["o:41"] }, """{"objectIds":["o:41"]}""");
        yield return (new DeleteElementsResult { DeletedCount = 3, Warnings = [] }, """{"deletedCount":3,"warnings":[]}""");

        yield return (new SelectionState { DocumentId = "d:1", ObjectIds = ["o:41"] }, """{"documentId":"d:1","objectIds":["o:41"]}""");
        yield return (new SelectObjectsRequest { ObjectIds = ["o:41"] }, """{"objectIds":["o:41"]}""");
        yield return (new ShowObjectsRequest { ObjectIds = ["o:41"] }, """{"objectIds":["o:41"]}""");
        yield return (new PickObjectRequest { PickKind = PickKind.SubElement }, """{"pickKind":"subElement"}""");
        yield return (new PickObjectResult { ObjectId = "o:60" }, """{"objectId":"o:60"}""");

        yield return (new GeometryState { Shapes = [new DrawnShape { ShapeId = "s:1", ObjectId = "o:41", ShapeKind = ShapeKind.BoundingBox, DocumentId = "d:1", Path = "850211", Name = "Interior - Partition" }] }, """{"shapes":[{"shapeId":"s:1","objectId":"o:41","shapeKind":"boundingBox","documentId":"d:1","path":"850211","name":"Interior - Partition"}]}""");
        yield return (new GeometryState { Shapes = [new DrawnShape { ShapeId = "s:2", ObjectId = "o:43", ShapeKind = ShapeKind.Face, DocumentId = "d:1", Path = "850211.GetSideFaces()[0]", Name = "Face", ErrorMessage = "The buffer is invalid." }] }, """{"shapes":[{"shapeId":"s:2","objectId":"o:43","shapeKind":"face","documentId":"d:1","path":"850211.GetSideFaces()[0]","name":"Face","errorMessage":"The buffer is invalid."}]}""");
        yield return (new DrawShapeRequest { ObjectId = "o:41", Style = new ShapeStyle { Color = "#FF8800", TransparencyPercent = 40 } }, """{"objectId":"o:41","style":{"color":"#FF8800","transparencyPercent":40}}""");
        yield return (new DrawShapeRequest { ObjectId = "o:43", Style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 20, Parts = [new ShapePartStyle { Part = ShapePart.Mesh, Color = "#1E51FF", IsVisible = true }, new ShapePartStyle { Part = ShapePart.Normals, IsVisible = false }], ExtrusionMillimeters = 50 } }, """{"objectId":"o:43","style":{"color":"#1E90FF","transparencyPercent":20,"parts":[{"part":"mesh","color":"#1E51FF","isVisible":true},{"part":"normals","isVisible":false}],"extrusionMillimeters":50}}""");
        yield return (new DrawShapeRequest { ObjectId = "o:44", Style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 20, DiameterMillimeters = 12.5 } }, """{"objectId":"o:44","style":{"color":"#1E90FF","transparencyPercent":20,"diameterMillimeters":12.5}}""");
        yield return (new DrawShapeRequest { ObjectId = "o:45", Style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 0, AxisLengthMillimeters = 150 } }, """{"objectId":"o:45","style":{"color":"#1E90FF","transparencyPercent":0,"axisLengthMillimeters":150}}""");
        yield return (new DrawShapeRequest { ObjectId = "o:46", Style = new ShapeStyle { Color = "#1E90FF", TransparencyPercent = 20, ScalePercent = 125 } }, """{"objectId":"o:46","style":{"color":"#1E90FF","transparencyPercent":20,"scalePercent":125}}""");
        yield return (new DrawShapeResult { ShapeId = "s:1" }, """{"shapeId":"s:1"}""");
        yield return (new HideShapesRequest { ShapeIds = ["s:1"] }, """{"shapeIds":["s:1"]}""");

        yield return (new GetEventNamesResult { Names = ["Autodesk.Revit.UI.UIApplication.Idling"] }, """{"names":["Autodesk.Revit.UI.UIApplication.Idling"]}""");
        yield return (new SubscribeRequest { Names = ["Autodesk.Revit.UI.UIApplication.Idling"] }, """{"names":["Autodesk.Revit.UI.UIApplication.Idling"]}""");
        yield return (new RecordedEvent { Name = "Autodesk.Revit.UI.UIApplication.Idling", RaisedAt = new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero), ObjectId = "o:70", CalledFrom = "Tower.Tools.Command.Execute" }, """{"name":"Autodesk.Revit.UI.UIApplication.Idling","raisedAt":"2026-12-28T09:30:00+00:00","objectId":"o:70","calledFrom":"Tower.Tools.Command.Execute"}""");

        yield return (new GetModulesResult { Modules = [new LoadedModule { Name = "RevitAPI", Version = "27.0.4.0", FullName = "RevitAPI, Version=27.0.4.0", LoadContext = "Default", Path = "RevitAPI.dll" }] }, """{"modules":[{"name":"RevitAPI","version":"27.0.4.0","fullName":"RevitAPI, Version=27.0.4.0","loadContext":"Default","path":"RevitAPI.dll"}]}""");
        yield return (new GetIdentifierClassesResult { Classes = [new IdentifierClass { Name = "BuiltInParameter", Identifiers = [new ApiIdentifier { Name = "ALL_MODEL_MARK", Value = "-1001203" }] }] }, """{"classes":[{"name":"BuiltInParameter","identifiers":[{"name":"ALL_MODEL_MARK","value":"-1001203"}]}]}""");
        yield return (new ReadIdentifiersRequest { Class = "UnitTypeId" }, """{"class":"UnitTypeId"}""");
        yield return (new IdentifierClass { Name = "UnitTypeId", Identifiers = [new ApiIdentifier { Name = "Millimeters", Value = "autodesk.unit.unit:millimeters-1.0.1", Label = "Millimeters" }] }, """{"name":"UnitTypeId","identifiers":[{"name":"Millimeters","value":"autodesk.unit.unit:millimeters-1.0.1","label":"Millimeters"}]}""");
        yield return (new RevitConfiguration { Path = "Revit.ini", DefaultPath = "UserDataCache/Revit.ini", JournalPath = "journal.0042.txt" }, """{"path":"Revit.ini","defaultPath":"UserDataCache/Revit.ini","journalPath":"journal.0042.txt"}""");
        yield return (new RunActionRequest { ObjectId = "o:41", ActionId = "delete" }, """{"objectId":"o:41","actionId":"delete"}""");
        yield return (new RunActionResult { ObjectIds = ["o:41"] }, """{"objectIds":["o:41"]}""");

        yield return (new GetReferencesResult { TargetFramework = "net10.0-windows", RevitVersion = "2027", AssemblyPaths = ["RevitAPI.dll"], DumpSource = "class Dump;" }, """{"targetFramework":"net10.0-windows","revitVersion":"2027","assemblyPaths":["RevitAPI.dll"],"dumpSource":"class Dump;"}""");
        yield return (new RunScriptRequest { AssemblyPath = "check-walls.dll", Arguments = ["--level", "1"], DocumentId = "d:1", ShouldCommit = true, MaxItemCount = 30, MaxTextLength = 80 }, """{"assemblyPath":"check-walls.dll","arguments":["--level","1"],"documentId":"d:1","shouldCommit":true,"maxItemCount":30,"maxTextLength":80}""");

        yield return (new RegisterSessionRequest { ProtocolVersion = "1.0", Session = Revit }, $$"""{"protocolVersion":"1.0","session":{{RevitJson}}}""");
        yield return (new ListSessionsRequest { ProtocolVersion = "1.0" }, """{"protocolVersion":"1.0"}""");
        yield return (new ListSessionsResult { Sessions = [Revit] }, $$"""{"sessions":[{{RevitJson}}]}""");
        yield return (new ConnectSessionRequest { ProcessId = 13924, PipeName = "RevitLookup.1" }, """{"processId":13924,"pipeName":"RevitLookup.1"}""");
        yield return (new ConnectClientRequest { PipeName = "RevitLookup.1" }, """{"pipeName":"RevitLookup.1"}""");

        yield return (new UpdateState { Stage = UpdateStage.Failed, Releases = [new UpdateRelease { Name = "2027.1.0", Version = "2021.6.0", Notes = "- Faster search", PublishedAt = new DateTimeOffset(2026, 12, 14, 8, 30, 0, TimeSpan.Zero), PageUrl = "https://example.com/2027.1.0", DownloadUrl = "https://example.com/2021.6.0.msi", SizeBytes = 4096 }, new UpdateRelease { Name = "2027.0.4", Notes = string.Empty, PublishedAt = new DateTimeOffset(2026, 11, 9, 8, 30, 0, TimeSpan.Zero), PageUrl = "https://example.com/2027.0.4" }], DownloadedBytes = 1024, Failure = new UpdateFailure { Step = UpdateStep.Installation, Cause = UpdateFailureCause.Installer, Code = 1603, CanRetry = false }, CheckedAt = new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero) }, """{"stage":"failed","releases":[{"name":"2027.1.0","version":"2021.6.0","notes":"- Faster search","publishedAt":"2026-12-14T08:30:00+00:00","pageUrl":"https://example.com/2027.1.0","downloadUrl":"https://example.com/2021.6.0.msi","sizeBytes":4096},{"name":"2027.0.4","notes":"","publishedAt":"2026-11-09T08:30:00+00:00","pageUrl":"https://example.com/2027.0.4"}],"downloadedBytes":1024,"failure":{"step":"installation","cause":"installer","code":1603,"canRetry":false},"checkedAt":"2026-12-28T09:30:00+00:00"}""");

        yield return (new ProtocolMismatchError { ProtocolVersion = "1.0", ProductVersion = "2027.1.0" }, """{"protocolVersion":"1.0","productVersion":"2027.1.0"}""");
        yield return (new RequestTimeoutError { WaitReason = WaitReason.CommandActive }, """{"waitReason":"commandActive"}""");
        yield return (new RequestTimeoutError { WaitReason = WaitReason.ScriptActive }, """{"waitReason":"scriptActive"}""");
        yield return (new ObjectDeletedError { ObjectIds = ["o:42"] }, """{"objectIds":["o:42"]}""");
        yield return (new DocumentClosedError(), "{}");
        yield return (new NotFoundError { MissingPart = "WallTypes" }, """{"missingPart":"WallTypes"}""");
        yield return (new InvalidArgumentError { ParameterName = "index", Message = "Enter a GUID." }, """{"parameterName":"index","message":"Enter a GUID."}""");
        yield return (new RevitRejectedError { Messages = ["The walls overlap."] }, """{"messages":["The walls overlap."]}""");
    }

    /// <summary>
    ///     Returns a sample of every kind of a preview.
    /// </summary>
    public static IEnumerable<(ObjectPreview Contract, string Json)> Previews()
    {
        yield return (new CompoundStructurePreview { Layers = [new CompoundStructureLayer { Function = "Structure", Material = "Metal Stud", MaterialElement = new ElementReference { DocumentId = "d:1", ElementId = 575239 }, Color = "#C0C0C0", WidthMillimeters = 92, Width = Quantity }], Width = Quantity }, $$"""{"kind":"compoundStructure","layers":[{"function":"Structure","material":"Metal Stud","materialElement":{"documentId":"d:1","elementId":575239},"color":"#C0C0C0","widthMillimeters":92,"width":{{QuantityJson}}}],"width":{{QuantityJson}}}""");
        yield return (new RoomBoundaryPreview { Loops = [new BoundaryLoop { Segments = [new BoundarySegment { Points = [new BoundaryPoint { XMillimeters = 0, YMillimeters = 0 }, new BoundaryPoint { XMillimeters = 0, YMillimeters = 6500.5 }] }] }], Area = Quantity }, $$"""{"kind":"roomBoundary","loops":[{"segments":[{"points":[{"xMillimeters":0,"yMillimeters":0},{"xMillimeters":0,"yMillimeters":6500.5}]}]}],"area":{{QuantityJson}}}""");
        yield return (new ShapePreview { ShapeKind = ShapeKind.Face, DocumentId = "d:1", Path = "850211.GetSideFaces()[0]", Points = [new ShapePoint { XMillimeters = 0, YMillimeters = 0, ZMillimeters = 0 }, new ShapePoint { XMillimeters = 900, YMillimeters = 0, ZMillimeters = 0 }, new ShapePoint { XMillimeters = 900, YMillimeters = 0, ZMillimeters = 2100.5 }], Triangles = [0, 1, 2], Lines = [[0, 1, 2, 0]] }, """{"kind":"shape","shapeKind":"face","documentId":"d:1","path":"850211.GetSideFaces()[0]","points":[{"xMillimeters":0,"yMillimeters":0,"zMillimeters":0},{"xMillimeters":900,"yMillimeters":0,"zMillimeters":0},{"xMillimeters":900,"yMillimeters":0,"zMillimeters":2100.5}],"triangles":[0,1,2],"lines":[[0,1,2,0]]}""");
        yield return (new ShapePreview { ShapeKind = ShapeKind.BoundingBox, DocumentId = "d:1", Path = "850211.Geometry.GetBoundingBox()", Points = [], Size = [Quantity, Quantity, Quantity] }, $$"""{"kind":"shape","shapeKind":"boundingBox","documentId":"d:1","path":"850211.Geometry.GetBoundingBox()","points":[],"triangles":[],"lines":[],"size":[{{QuantityJson}},{{QuantityJson}},{{QuantityJson}}]}""");
        yield return (new SheetPreview { WidthMillimeters = 841, HeightMillimeters = 594, Width = Quantity, Height = Quantity, Viewports = [new SheetViewport { Name = "Level 1", XMillimeters = 40, YMillimeters = 40, WidthMillimeters = 420, HeightMillimeters = 514 }] }, $$"""{"kind":"sheet","widthMillimeters":841,"heightMillimeters":594,"width":{{QuantityJson}},"height":{{QuantityJson}},"viewports":[{"name":"Level 1","xMillimeters":40,"yMillimeters":40,"widthMillimeters":420,"heightMillimeters":514}]}""");
        yield return (new ColorPreview { Color = "#AA5C46" }, """{"kind":"color","color":"#AA5C46"}""");
        yield return (new ImagePreview { MediaType = "image/png", Content = [0x89, 0x50, 0x4E, 0x47] }, """{"kind":"image","mediaType":"image/png","content":"iVBORw=="}""");
        yield return (new UnknownPreview(), """{"kind":"unknown"}""");
    }

    /// <summary>
    ///     Returns a sample of each kind of the output of a script.
    /// </summary>
    public static IEnumerable<(ScriptOutput Contract, string Json)> Outputs()
    {
        yield return (new TextOutput { Text = "42 walls\n" }, """{"kind":"text","text":"42 walls\n"}""");
        yield return (new ErrorOutput { Text = "No walls\n" }, """{"kind":"error","text":"No walls\n"}""");
        yield return (new ObjectOutput { Value = new ObjectValue { ObjectId = "o:41", Text = "Interior - Partition, ID850211" }, MemberPaths = ["Name"], Objects = [new DumpedObject { Path = "850211", Members = [new InspectedMember { Kind = MemberKind.Property, Name = "Name", DeclaringType = "Autodesk.Revit.DB.Element", ReturnType = "System.String", CanWrite = true, State = MemberState.Evaluated, Value = new TextValue { Text = "Interior - Partition" } }], MemberCount = 1 }] }, """{"kind":"object","value":{"kind":"object","objectId":"o:41","text":"Interior - Partition, ID850211"},"memberPaths":["Name"],"objects":[{"path":"850211","members":[{"kind":"property","name":"Name","declaringType":"Autodesk.Revit.DB.Element","returnType":"System.String","canWrite":true,"state":"evaluated","value":{"kind":"text","text":"Interior - Partition"}}],"memberCount":1}]}""");
        yield return (new FailureOutput { Text = "Line is too short.", IsRolledBack = true }, """{"kind":"failure","text":"Line is too short.","isRolledBack":true}""");
        yield return (new ExitOutput { ExitCode = 1, Exception = new ScriptException { Type = "System.InvalidOperationException", Message = "No walls", FilePath = "check-walls.cs", LineNumber = 6 }, HasUndoneChanges = true }, """{"kind":"exit","exitCode":1,"exception":{"type":"System.InvalidOperationException","message":"No walls","filePath":"check-walls.cs","lineNumber":6},"hasUndoneChanges":true}""");
        yield return (new UnknownOutput(), """{"kind":"unknown"}""");
    }

    /// <summary>
    ///     Returns a sample of every kind of a value.
    /// </summary>
    public static IEnumerable<(InspectedValue Contract, string Json)> Values()
    {
        yield return (new NullValue { Shape = NullShape.Object, Text = "null" }, """{"kind":"null","shape":"object","text":"null"}""");
        yield return (new VoidValue { Text = "No return value" }, """{"kind":"void","text":"No return value"}""");
        yield return (new TextValue { Text = "Gypsum" }, """{"kind":"text","text":"Gypsum"}""");
        yield return (new TextValue { Length = 5000, Text = "Gyp" }, """{"kind":"text","length":5000,"text":"Gyp"}""");
        yield return (new BooleanValue { Value = true, Text = "true" }, """{"kind":"boolean","value":true,"text":"true"}""");
        yield return (new NumberValue { Value = 0.625, Text = "0.625" }, """{"kind":"number","value":0.625,"text":"0.625"}""");
        yield return (new NumberValue { Value = double.NaN, Text = "NaN" }, """{"kind":"number","value":"NaN","text":"NaN"}""");
        yield return (new QuantityValue { Value = 3048, Unit = "mm", InternalValue = 10, Text = "3048 mm" }, """{"kind":"quantity","value":3048,"unit":"mm","internalValue":10,"text":"3048 mm"}""");
        yield return (new VectorValue { X = 0, Y = -1, Z = double.PositiveInfinity, Text = "0, -1, Infinity" }, """{"kind":"vector","x":0,"y":-1,"z":"Infinity","text":"0, -1, Infinity"}""");
        yield return (new VectorValue { X = 10, Y = 10, Z = 10, Quantities = [Quantity, Quantity, Quantity], Text = "10, 10, 10" }, $$"""{"kind":"vector","x":10,"y":10,"z":10,"quantities":[{{QuantityJson}},{{QuantityJson}},{{QuantityJson}}],"text":"10, 10, 10"}""");
        yield return (new ColorValue { Hex = "#E4E2DC", Text = "#E4E2DC" }, """{"kind":"color","hex":"#E4E2DC","text":"#E4E2DC"}""");
        yield return (new EnumValue { Name = "NonBearing", Text = "NonBearing" }, """{"kind":"enum","name":"NonBearing","text":"NonBearing"}""");
        yield return (new FileValue { Path = "Tower.rvt", Text = "Tower.rvt" }, """{"kind":"file","path":"Tower.rvt","text":"Tower.rvt"}""");
        yield return (new ForgeTypeIdValue { Id = "autodesk.unit.unit:millimeters-1.0.1", Label = "Millimeters", Text = "Millimeters" }, """{"kind":"forgeTypeId","id":"autodesk.unit.unit:millimeters-1.0.1","label":"Millimeters","text":"Millimeters"}""");
        yield return (new InvalidElementIdValue { Text = "-1" }, """{"kind":"invalidElementId","text":"-1"}""");
        yield return (new ImageValue { ObjectId = "o:43", WidthPixels = 32, HeightPixels = 32, Text = "32 × 32 pixels" }, """{"kind":"image","objectId":"o:43","widthPixels":32,"heightPixels":32,"text":"32 \u00D7 32 pixels"}""");
        yield return (new ObjectValue { ObjectId = "o:42", Text = "Interior - Partition, ID6515" }, """{"kind":"object","objectId":"o:42","text":"Interior - Partition, ID6515"}""");
        yield return (new ObjectValue { ObjectId = "o:42", Text = "Interior - Partition, ID6515", Identity = "d:1/6515" }, """{"kind":"object","objectId":"o:42","identity":"d:1/6515","text":"Interior - Partition, ID6515"}""");
        yield return (new ObjectValue { ObjectId = "o:44", Text = "Line, 3048 mm", Quantity = Quantity }, $$"""{"kind":"object","objectId":"o:44","quantity":{{QuantityJson}},"text":"Line, 3048 mm"}""");
        yield return (new CollectionValue { ObjectId = "o:45", ItemCount = 5, FirstItems = ["Line, 3048 mm", "850211"], FirstQuantities = [Quantity, null], Text = "5 items" }, $$"""{"kind":"collection","objectId":"o:45","itemCount":5,"firstItems":["Line, 3048 mm","850211"],"firstQuantities":[{{QuantityJson}},null],"text":"5 items"}""");
        yield return (new CollectionValue { ObjectId = "o:43", ItemCount = 35, FirstItems = ["850211", "850212"], Text = "35 items" }, """{"kind":"collection","objectId":"o:43","itemCount":35,"firstItems":["850211","850212"],"text":"35 items"}""");
        yield return (new UnknownValue { Text = "Hologram" }, """{"kind":"unknown","text":"Hologram"}""");
    }
}
