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

using System.Text.Json.Serialization;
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

namespace RevitLookup.Contracts.Serialization;

/// <summary>
///     Contains the JSON metadata of every request, response, event, and error of the contracts.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, RespectNullableAnnotations = true, GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(InitializeRequest))]
[JsonSerializable(typeof(InitializeResult))]
[JsonSerializable(typeof(SessionState))]
[JsonSerializable(typeof(OpenDocument))]
[JsonSerializable(typeof(WindowRequest))]
[JsonSerializable(typeof(GetRootsRequest))]
[JsonSerializable(typeof(GetChildrenRequest))]
[JsonSerializable(typeof(GetObjectsRequest))]
[JsonSerializable(typeof(GetObjectsResult))]
[JsonSerializable(typeof(GetBranchesRequest))]
[JsonSerializable(typeof(GetBranchesResult))]
[JsonSerializable(typeof(FindRowsRequest))]
[JsonSerializable(typeof(TreeRows))]
[JsonSerializable(typeof(OpenObjectRequest))]
[JsonSerializable(typeof(InspectedObject))]
[JsonSerializable(typeof(DescribeObjectsRequest))]
[JsonSerializable(typeof(DescribeObjectsResult))]
[JsonSerializable(typeof(GetItemsRequest))]
[JsonSerializable(typeof(GetItemsResult))]
[JsonSerializable(typeof(GetMembersRequest))]
[JsonSerializable(typeof(InspectedMembers))]
[JsonSerializable(typeof(ReadMembersRequest))]
[JsonSerializable(typeof(ReadMembersResult))]
[JsonSerializable(typeof(EvaluateMemberRequest))]
[JsonSerializable(typeof(InspectedMember))]
[JsonSerializable(typeof(GetPreviewRequest))]
[JsonSerializable(typeof(ObjectPreview))]
[JsonSerializable(typeof(ConvertNumberRequest))]
[JsonSerializable(typeof(ConvertNumberResult))]
[JsonSerializable(typeof(ReleaseObjectsRequest))]
[JsonSerializable(typeof(FindElementsRequest))]
[JsonSerializable(typeof(FindElementsResult))]
[JsonSerializable(typeof(WriteMembersRequest))]
[JsonSerializable(typeof(WriteMembersResult))]
[JsonSerializable(typeof(DeleteElementsRequest))]
[JsonSerializable(typeof(DeleteElementsResult))]
[JsonSerializable(typeof(SelectionState))]
[JsonSerializable(typeof(SelectObjectsRequest))]
[JsonSerializable(typeof(ShowObjectsRequest))]
[JsonSerializable(typeof(PickObjectRequest))]
[JsonSerializable(typeof(PickObjectResult))]
[JsonSerializable(typeof(GeometryState))]
[JsonSerializable(typeof(DrawShapeRequest))]
[JsonSerializable(typeof(DrawShapeResult))]
[JsonSerializable(typeof(HideShapesRequest))]
[JsonSerializable(typeof(GetEventNamesResult))]
[JsonSerializable(typeof(SubscribeRequest))]
[JsonSerializable(typeof(RecordedEvent))]
[JsonSerializable(typeof(GetModulesResult))]
[JsonSerializable(typeof(GetIdentifierClassesResult))]
[JsonSerializable(typeof(ReadIdentifiersRequest))]
[JsonSerializable(typeof(IdentifierClass))]
[JsonSerializable(typeof(RevitConfiguration))]
[JsonSerializable(typeof(RunActionRequest))]
[JsonSerializable(typeof(RunActionResult))]
[JsonSerializable(typeof(GetReferencesResult))]
[JsonSerializable(typeof(RunScriptRequest))]
[JsonSerializable(typeof(ScriptOutput))]
[JsonSerializable(typeof(RegisterSessionRequest))]
[JsonSerializable(typeof(ListSessionsRequest))]
[JsonSerializable(typeof(ListSessionsResult))]
[JsonSerializable(typeof(ConnectSessionRequest))]
[JsonSerializable(typeof(ConnectClientRequest))]
[JsonSerializable(typeof(UpdateState))]
[JsonSerializable(typeof(ProtocolMismatchError))]
[JsonSerializable(typeof(RequestTimeoutError))]
[JsonSerializable(typeof(ObjectDeletedError))]
[JsonSerializable(typeof(DocumentClosedError))]
[JsonSerializable(typeof(NotFoundError))]
[JsonSerializable(typeof(RevitRejectedError))]
[JsonSerializable(typeof(InvalidArgumentError))]
public sealed partial class ContractJsonContext : JsonSerializerContext;
